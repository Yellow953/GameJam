// An unlit sprite smeared along one direction: motion blur for something sweeping past, like fan blades.
// _Blur is the smear length as a fraction of the sprite (0 = sharp) and _BlurDir the direction in the
// sprite's own UV space; Fan sets both per blade from how fast it turns.
Shader "GameJam/Sprite Motion Blur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Blur ("Blur length", Range(0, 0.5)) = 0
        _BlurDir ("Blur direction (UV)", Vector) = (1, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float _Blur;
                float4 _BlurDir;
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
                // Average evenly spaced samples across the smear, weighting the middle a little more. Colour is
                // weighted by alpha so the transparent surroundings don't darken the edges.
                const int Samples = 11;
                half3 colour = 0;
                half alpha = 0;
                half weights = 0;
                for (int i = 0; i < Samples; i++)
                {
                    float t = i / (Samples - 1.0) - 0.5;
                    half weight = 1.0 - abs(t);
                    half4 texel = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + t * _Blur * _BlurDir.xy);
                    colour += texel.rgb * texel.a * weight;
                    alpha += texel.a * weight;
                    weights += weight;
                }
                half3 rgb = alpha > 0.0001 ? colour / alpha : 0;
                return half4(rgb, alpha / weights) * input.color;
            }
            ENDHLSL
        }
    }
}
