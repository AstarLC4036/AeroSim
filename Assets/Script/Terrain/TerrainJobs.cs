using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using static AeroSim.Terrain.TerrainGenerator;

namespace AeroSim.Terrain
{
    /// <summary>
    /// Height field of one chunk plus a one vertex apron around it. The apron costs
    /// <c>(res + 3)^2 - (res + 1)^2</c> extra samples and lets the vertex pass read its four
    /// neighbours instead of sampling the noise four more times per vertex.
    /// </summary>
    /// <remarks>
    /// <see cref="NoiseLayer"/> is a plain struct (enum, three values and the 4 byte PerlinNoise),
    /// so the generator can copy the inspector array straight into a NativeArray and hand it to
    /// this job without any intermediate representation.
    /// <para>FloatMode.Strict on purpose: with fast math the tail batch of a parallel loop can
    /// vectorize differently from the full batches, and the same world position could then come out
    /// with two different heights depending on which chunk asked for it. On a shared edge that is a
    /// visible crack, so the noise stays strictly reproducible.</para>
    /// </remarks>
    [BurstCompile(FloatMode = FloatMode.Strict)]
    public struct HeightFieldJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<NoiseLayer> layers;

        // The DEM container must be a direct field: the job validator walks the job struct, and a
        // NativeArray nested inside another struct field is reported as an unassigned
        // UNKNOWN_OBJECT_TYPE container. The scalars stay flat for the same reason, and 'useDem' is
        // what selects the DEM path (the container itself is always constructed, see the placeholder
        // the generator keeps for chunks outside the dataset).
        [ReadOnly] public NativeArray<ushort> demHeights;
        public bool useDem;
        public int demWidth, demHeight;
        public float demMetersPerPixel, demBaseMeters, demMetersPerUnit, demOriginX, demOriginZ;
        public float originX;
        public float originZ;
        public float spacing;
        public int side;                                  // vertices per edge (res + 1)
        [WriteOnly] public NativeArray<float> heights;    // (side + 2) squared, x fastest

        public void Execute(int index)
        {
            int apSide = side + 2;
            int row = index / apSide;
            int z = row - 1;                              // -1 .. side
            int x = index - row * apSide - 1;             // -1 .. side

            float px = originX + x * spacing;
            float pz = originZ + z * spacing;

            float height = 0f;

            // A real DEM wins when one was handed in. The noise layers stay as the fallback for chunks
            // outside the dataset, and for pure procedural test scenes.
            if (useDem)
            {
                heights[index] = SampleDem(px, pz);
                return;
            }

            for (int i = 0; i < layers.Length; i++)
            {
                height += layers[i].GetHeight(px, pz);
            }

            heights[index] = height;
        }

        /// <summary>
        /// Bilinear read of the DEM. Deliberately the same maths as <see cref="DemLevel.Sample"/>,
        /// kept inlined here so the job owns everything it touches.
        /// </summary>
        private float SampleDem(float px, float pz)
        {
            float u = (px - demOriginX) / demMetersPerPixel;
            float v = (pz - demOriginZ) / demMetersPerPixel;

            int x0 = (int)math.clamp(math.floor(u), 0f, demWidth - 1);
            int y0 = (int)math.clamp(math.floor(v), 0f, demHeight - 1);
            int x1 = math.min(x0 + 1, demWidth - 1);
            int y1 = math.min(y0 + 1, demHeight - 1);

            float fx = math.saturate(u - x0);
            float fy = math.saturate(v - y0);

            float a = demHeights[y0 * demWidth + x0];
            float b = demHeights[y0 * demWidth + x1];
            float c = demHeights[y1 * demWidth + x0];
            float d = demHeights[y1 * demWidth + x1];

            return demBaseMeters + math.lerp(math.lerp(a, b, fx), math.lerp(c, d, fx), fy) * demMetersPerUnit;
        }
    }

    /// <summary>Vertices and normals of one chunk, taken from its height field.</summary>
    [BurstCompile(FloatMode = FloatMode.Strict)]
    public struct ChunkMeshJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> heights;     // (side + 2) squared, x fastest
        public float spacing;
        public int side;                                  // vertices per edge (res + 1)
        [WriteOnly] public NativeArray<Vector3> vertices; // local space, x fastest
        [WriteOnly] public NativeArray<Vector3> normals;

        public void Execute(int index)
        {
            int apSide = side + 2;
            int row = index / side;
            int z = row;
            int x = index - row * side;

            int centre = (z + 1) * apSide + x + 1;

            vertices[index] = new Vector3(x * spacing, heights[centre], z * spacing);

            // The normal of a height field is (-dh/dx, 1, -dh/dz). The 1/(2 * spacing) of the
            // central difference cancels in the normalisation, so the raw differences are used.
            float dhdx = heights[centre + 1] - heights[centre - 1];
            float dhdz = heights[centre + apSide] - heights[centre - apSide];

            float nx = -dhdx;
            float ny = 2f * spacing;
            float nz = -dhdz;
            float inv = 1f / math.sqrt(nx * nx + ny * ny + nz * nz);

            normals[index] = new Vector3(nx * inv, ny * inv, nz * inv);
        }
    }

    /// <summary>
    /// Skirt for one chunk: a vertical wall hanging under the four edges, so neighbouring LOD levels cannot
    /// show a crack. Normals are taken from the edge vertices, which keeps the lighting continuous across
    /// the seam; the terrain shader also flips downward normals, as a second line of defence.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Strict)]
    public struct ChunkSkirtJob : IJob
    {
        [ReadOnly] public NativeArray<float> heights;      // (side + 2) squared, x fastest
        public float spacing;
        public int side;                                   // vertices per edge (res + 1)
        public float depth;                                // how far the wall hangs down
        public int vertexBase;                             // first skirt vertex in the arrays below
        [WriteOnly] public NativeArray<Vector3> vertices;  // grid + skirt; only the skirt range is written
        [WriteOnly] public NativeArray<Vector3> normals;

        /// <summary>Vertices in one ring: the four edges of a side x side grid, corners counted once.</summary>
        public static int Perimeter(int side) => (side - 1) * 4;

        public void Execute()
        {
            int perimeter = Perimeter(side);
            int apSide = side + 2;
            int last = side - 1;

            int p = 0;
            // Bottom row, right column, top row backwards, left column backwards: one closed ring, so the
            // quad (p, p + 1) always spans a real edge segment.
            for (int pass = 0; pass < 4; pass++)
            {
                for (int k = 0; k < last; k++)
                {
                    int x = 0, z = 0;
                    switch (pass)
                    {
                        case 0: x = k;    z = 0;    break;
                        case 1: x = last; z = k;    break;
                        case 2: x = last - k; z = last; break;
                        default: x = 0;   z = last - k; break;
                    }

                    int centre = (z + 1) * apSide + x + 1;
                    Vector3 top = new Vector3(x * spacing, heights[centre], z * spacing);
                    Vector3 bottom = top - new Vector3(0f, depth, 0f);

                    float dhdx = heights[centre + 1] - heights[centre - 1];
                    float dhdz = heights[centre + apSide] - heights[centre - apSide];
                    float nx = -dhdx;
                    float ny = 2f * spacing;
                    float nz = -dhdz;
                    float inv = 1f / math.sqrt(nx * nx + ny * ny + nz * nz);
                    Vector3 normal = new Vector3(nx * inv, ny * inv, nz * inv);

                    vertices[vertexBase + p] = top;
                    normals[vertexBase + p] = normal;
                    vertices[vertexBase + perimeter + p] = bottom;
                    normals[vertexBase + perimeter + p] = normal;

                    p++;
                }
            }
        }
    }

    /// <summary>
    /// Local space bounds of a finished chunk. One thread, a fraction of a millisecond: cheap
    /// enough to avoid RecalculateBounds (and its temporaries) on the main thread.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Strict)]
    public struct ChunkBoundsJob : IJob
    {
        [ReadOnly] public NativeArray<Vector3> vertices;
        public float size;
        [WriteOnly] public NativeArray<Bounds> bounds;    // one element

        public void Execute()
        {
            float minY = float.MaxValue;
            float maxY = float.MinValue;

            for (int i = 0; i < vertices.Length; i++)
            {
                float y = vertices[i].y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            if (vertices.Length == 0)
            {
                minY = 0f;
                maxY = 0f;
            }

            // A perfectly flat chunk would otherwise get a zero sized bound.
            float halfExtentY = math.max(maxY - minY, 0.01f) * 0.5f;
            float centreY = (minY + maxY) * 0.5f;

            bounds[0] = new Bounds(
                new Vector3(size * 0.5f, centreY, size * 0.5f),
                new Vector3(size, halfExtentY * 2f, size));
        }
    }
}
