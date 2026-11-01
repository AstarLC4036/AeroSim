// Writes a stencil reference into the buffer without drawing anything, so HUD glass can be clipped to it.
//
// Put this on the mask geometry and AeroSim/HUD Glass on the glass with Comp = Equal (3) and the same
// Ref. The queue sits just before Transparent so the mask is always written first.
Shader "AeroSim/HUD Stencil Mask"
{
    Properties
    {
        _StencilRef ("Stencil Ref", Range(0, 255)) = 1
        _StencilWriteMask ("Stencil Write Mask", Range(0, 255)) = 255
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent-1"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        ColorMask 0
        ZWrite Off
        ZTest LEqual
        Cull Off

        Pass
        {
            Name "HudStencilMask"
            Tags { "LightMode" = "SRPDefaultUnlit" }

            Stencil
            {
                Ref [_StencilRef]
                WriteMask [_StencilWriteMask]
                Comp Always
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _StencilRef;
                float _StencilWriteMask;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(0, 0, 0, 0);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
