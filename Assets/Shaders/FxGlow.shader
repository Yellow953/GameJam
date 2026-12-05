// A soft additive glow: a round dot (sparks, flashes) or, with _Ring above 0, a ring. Tinted by the vertex
// colour (sprite or particle colour), whose alpha fades it.
Shader "GameJam/Fx Glow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (unused)", 2D) = "white" {}
        [HDR] _Color ("Colour", Color) = (1, 1, 1, 1)
        _Ring ("Ring radius (0 = soft dot)", Range(0, 0.5)) = 0
        _Softness ("Ring softness", Range(0.01, 0.5)) = 0.15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Ring, _Softness;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float d = length(input.uv - 0.5) * 2.0;   // 0 in the middle, 1 at the edge
                float glow = _Ring <= 0.0 ? saturate(1.0 - d) : saturate(1.0 - abs(d - _Ring * 2.0) / _Softness);
                glow *= glow * input.color.a;
                return half4(_Color.rgb * input.color.rgb * glow, 0);
            }
            ENDHLSL
        }
    }
}
