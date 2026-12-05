// Hazard stripes (bands along the sprite, slightly slanted) over a sprite, only where the sprite is drawn (its alpha), sliding by _Offset.
// _Amount fades them in and out. Used over doors while they move.
Shader "GameJam/Fx Stripes"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _StripeColor ("Stripe colour", Color) = (0.08, 0.08, 0.1, 1)
        _Amount ("Amount", Range(0, 1)) = 0
        _Offset ("Slide", Float) = 0
        _Count ("Stripes across the sprite", Float) = 6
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
                half4 _StripeColor;
                float _Amount, _Offset, _Count;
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
                half shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float band = frac(input.uv.x * _Count + input.uv.y * 0.35 + _Offset); // bands along the length, slightly slanted
                float stripe = smoothstep(0.45, 0.5, band) * smoothstep(1.0, 0.95, band);
                return half4(_StripeColor.rgb, stripe * shape * _Amount * 0.55 * input.color.a);
            }
            ENDHLSL
        }
    }
}
