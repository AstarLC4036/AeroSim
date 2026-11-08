// Semi transparent HUD glass that doubles as a stencil mask.
//
// Intended flow: this glass writes the stencil (Comp = Always, Pass = Replace) while staying visible, and
// AeroSim/HUD Additive draws the HUD elements on top with Comp = Equal, so they only appear inside the
// glass. Set Comp to 3 (Equal) instead if this pane should itself be clipped by another mask.
//
// Compare function values: 1 Never, 2 Less, 3 Equal, 4 LessEqual, 5 Greater, 6 NotEqual, 7 GreaterEqual, 8 Always
// Stencil op values:       0 Keep, 1 Zero, 2 Replace, 3 IncrSat, 4 DecrSat, 5 Invert, 6 IncrWrap, 7 DecrWrap
Shader "AeroSim/HUD Glass"
{
    Properties
    {
        [HDR] _Color ("Tint (HDR)", Color) = (0.30, 0.85, 1.0, 0.25)
        _Intensity ("Intensity", Float) = 1
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
        _FresnelStrength ("Fresnel Strength", Range(0, 2)) = 0.6

        // Reflection probe / skybox reflection. Smoothness 1 is a mirror, 0 is fully diffuse.
        _Smoothness ("Smoothness", Range(0, 1)) = 0.85
        _ReflectionStrength ("Reflection Strength", Range(0, 8)) = 1
        _ReflectionBase ("Reflection At Face On", Range(0, 1)) = 0.15

        // Stencil state, driven as plain numbers so nothing in the inspector can break the parser.
        _StencilRef ("Stencil Ref", Range(0, 255)) = 1
        _StencilReadMask ("Stencil Read Mask", Range(0, 255)) = 255
        _StencilComp ("Stencil Comp", Range(0, 8)) = 8
        _StencilPass ("Stencil Pass", Range(0, 7)) = 2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            Name "HudGlass"
            // Explicit tag: without a LightMode URP can skip the pass entirely, which shows up as a
            // material that renders nothing no matter how the properties are set.
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Stencil
            {
                Ref [_StencilRef]
                ReadMask [_StencilReadMask]
                Comp [_StencilComp]
                Pass [_StencilPass]
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            // LerpWhiteTo comes from the core CommonMaterial.hlsl, and the lighting chain below uses it
            // without defining it. Include it first, the same way the terrain shaders do.
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            // Lighting.hlsl brings GlobalIllumination.hlsl together with the BRDFData / SurfaceData it needs,
            // so GlossyEnvironmentReflection is usable. Including GlobalIllumination.hlsl on its own fails
            // with "unrecognized identifier 'BRDFData'".
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float  _Intensity;
                float  _FresnelPower;
                float  _FresnelStrength;
                float  _Smoothness;
                float  _ReflectionStrength;
                float  _ReflectionBase;
                float  _StencilRef;
                float  _StencilReadMask;
                float  _StencilComp;
                float  _StencilPass;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = normals.normalWS;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));

                // Grazing angles get brighter, which is what makes a flat pane read as glass.
                float fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), _FresnelPower);
                float boost = 1.0 + fresnel * _FresnelStrength;

                float3 color = _Color.rgb * _Intensity * boost;
                float alpha = saturate(_Color.a * boost);

                // Reflection probe / skybox, Fresnel weighted like a real glass surface: strong at grazing
                // angles, almost nothing face on.
                float3 reflectVector = reflect(-viewDir, normalWS);
                float roughness = 1.0 - saturate(_Smoothness);
                float3 env = GlossyEnvironmentReflection(reflectVector, input.positionWS, roughness, 1.0);
                // Fresnel alone leaves a face on pane with no reflection at all, which is exactly how the
                // pilot looks through it; the base term guarantees some reflection at every angle.
                color += env * saturate(fresnel + _ReflectionBase) * _ReflectionStrength;

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
