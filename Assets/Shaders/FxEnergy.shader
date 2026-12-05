// Glowing energy along a strip (a laser beam, current in a wire), drawn additively so it brightens what's
// behind it. u runs along the strip and v across it. _Noise makes it churn as it flows; _Pulse turns it
// into separate pulses travelling along. Brightness above 1 ([HDR] _Color) blooms when bloom is on.
Shader "GameJam/Fx Energy"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (unused)", 2D) = "white" {}
        [HDR] _Color ("Colour", Color) = (1, 1, 1, 1)
        _Length ("Length along the strip (world units)", Float) = 1
        _Scroll ("Flow speed (units per second, signed)", Float) = 4
        _Phase ("How far the flow has moved (set by script instead of _Scroll)", Float) = 0
        _Noise ("Churn", Range(0, 1)) = 1
        _Pulse ("Pulses", Range(0, 1)) = 0
        _PulseSpacing ("Pulse spacing (units)", Float) = 1.5
        _PulseWidth ("Pulse width (units)", Float) = 0.5
        _Core ("Core width across", Range(0.05, 1)) = 0.6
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
                float _Length, _Scroll, _Phase, _Noise, _Pulse, _PulseSpacing, _PulseWidth, _Core;
            CBUFFER_END

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            // Smooth value noise, 0..1.
            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i), b = Hash(i + float2(1, 0)), c = Hash(i + float2(0, 1)), d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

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
                float along = input.uv.x * _Length;
                float across = abs(input.uv.y - 0.5) * 2.0;     // 0 in the middle, 1 at the edges
                float profile = saturate(1.0 - across / _Core);
                profile *= profile;

                float flowed = along - _Time.y * _Scroll - _Phase;
                float churn = Noise(float2(flowed * 2.5, input.uv.y * 3.0 + _Time.y * 1.7))
                            * Noise(float2(flowed * 6.0 + 13.0, input.uv.y * 5.0 - _Time.y * 2.3));
                float flow = lerp(1.0, 0.35 + 2.2 * churn, _Noise);

                float fromPulse = abs(frac(flowed / _PulseSpacing) - 0.5) * _PulseSpacing;
                float pulse = saturate(1.0 - fromPulse / (_PulseWidth * 0.5));
                pulse = lerp(1.0, pulse * pulse * 1.6, _Pulse);

                float glow = profile * flow * pulse * input.color.a;
                return half4(_Color.rgb * input.color.rgb * glow, 0);
            }
            ENDHLSL
        }
    }
}
