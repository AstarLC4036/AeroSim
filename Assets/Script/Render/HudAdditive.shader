// Additive transparent unlit shader for HUD elements that live inside a glass pane.
//
// The glass (AeroSim/HUD Glass) writes a stencil reference; this shader tests it, so the elements only show
// up where the glass is. Queue is Transparent+10 so everything here draws after the glass has written its
// stencil. Set Comp to 8 (Always) to ignore the mask entirely.
//
// Compare function values: 1 Never, 2 Less, 3 Equal, 4 LessEqual, 5 Greater, 6 NotEqual, 7 GreaterEqual, 8 Always
Shader "AeroSim/HUD Additive"
{
    Properties
    {
        [HDR] _Color ("Tint (HDR)", Color) = (0.20, 1.00, 0.45, 1)
        [MainTexture] _BaseMap ("Texture", 2D) = "white" {}
        _Intensity ("Intensity", Float) = 1

        _StencilRef ("Stencil Ref", Range(0, 255)) = 1
        _StencilReadMask ("Stencil Read Mask", Range(0, 255)) = 255
        _StencilComp ("Stencil Comp", Range(0, 8)) = 3
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        // Additive: straight alpha is ignored, brightness adds up. ZWrite off so elements never occlude.
        Blend One One
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            Name "HudAdditive"
            // Explicit tag: without a LightMode URP can skip the pass entirely.
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Stencil
            {
                Ref [_StencilRef]
                ReadMask [_StencilReadMask]
                Comp [_StencilComp]
                Pass Keep
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float4 _BaseMap_ST;
                float  _Intensity;
                float  _StencilRef;
                float  _StencilReadMask;
                float  _StencilComp;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // Vertex colours let one mesh carry per element tints; the texture alpha masks the shape.
                float4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                float3 rgb = tex.rgb * input.color.rgb * _Color.rgb * _Intensity;
                float  a   = tex.a * input.color.a * _Color.a;

                return half4(rgb * a, a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
