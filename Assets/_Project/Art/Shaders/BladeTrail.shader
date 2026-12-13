// The blade's trail: additive and unlit, with a soft edge, a bright core and a rounded tip.
// Vertex colour gives the glow's colour, and its alpha the fade.
Shader "Slice Rush/Blade Trail"
{
    Properties
    {
        [MainColor] _CoreColor("Core Colour", Color) = (1, 0.97, 0.86, 1)
        _CoreWidth("Core Width", Range(0.01, 1)) = 0.42
        _EdgeSoftness("Edge Softness", Range(0.01, 1)) = 0.85
        _GlowStrength("Glow Strength", Range(0, 2)) = 0.9
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+100"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "BladeTrail"
            Tags { "LightMode" = "UniversalForward" }

            // Adds light on top of everything, including fruit in front of the Z = 0 plane.
            Blend SrcAlpha One, Zero One
            Cull Off
            ZWrite Off
            ZTest Always

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _CoreColor;
                half _CoreWidth;
                half _EdgeSoftness;
                half _GlowStrength;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                half4 color : COLOR;
                float3 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 fromCentre : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;

                // Distance from the centre line across the trail, and from the finger in the tip.
                output.fromCentre = float2(input.uv.y * 2.0 - 1.0, input.uv.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half distance = length(input.fromCentre);
                half glow = 1.0h - smoothstep(1.0h - _EdgeSoftness, 1.0h, distance);
                half core = 1.0h - smoothstep(0.0h, _CoreWidth, distance);
                half3 light = input.color.rgb * (glow * _GlowStrength) + _CoreColor.rgb * core;
                return half4(light, input.color.a);
            }
            ENDHLSL
        }
    }
}
