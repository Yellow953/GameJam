// A wire drawn like an oscilloscope: three glowing lines (cyan, purple, green) round a faint centre line,
// each bending like a plucked string (two sine shapes in place, swelling and shrinking at different
// rates, so the line flexes rather than scrolls), with soft swells of light drifting along through them.
// Drawn additively on a strip (a LineRenderer): u runs along it, v across. The script drives the bending
// with _WaveTime and the swells with _Phase (units travelled, signed), so it can slow both down when
// nobody's on the wire. Both ends fade in so the lines don't start or stop abruptly.
Shader "GameJam/Fx Waves"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite (unused)", 2D) = "white" {}
        [HDR] _ColorA ("Wave 1", Color) = (0.25, 0.85, 1.6, 1)
        [HDR] _ColorB ("Wave 2", Color) = (0.75, 0.4, 1.4, 1)
        [HDR] _ColorC ("Wave 3", Color) = (0.35, 1.3, 0.6, 1)
        _Length ("Length along the strip (world units)", Float) = 1
        _Width ("Width across the strip (world units)", Float) = 0.75
        _Phase ("How far the swells of light have moved (units, signed)", Float) = 0
        _WaveTime ("How far the bending has got (set by script)", Float) = 0
        _PulseSpacing ("Distance between swells of light (units)", Float) = 1.6
        _Intensity ("Brightness", Float) = 1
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
                half4 _ColorA, _ColorB, _ColorC;
                float _Length, _Width, _Phase, _WaveTime, _PulseSpacing, _Intensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // Glow of one bending line at this point: a thin bright core and a soft halo around it, by the
            // distance to the curve (corrected for its slope so steep parts aren't thinner). The curve is two
            // sine shapes that stay in place (wavelengths l1, l2 in units, offsets o1, o2) with heights
            // swinging back and forth at rates w1, w2 - a vibrating string, not a moving one.
            float Line(float x, float y, float amp, float l1, float l2, float o1, float o2, float w1, float w2)
            {
                float k1 = TWO_PI / l1, k2 = TWO_PI / l2;
                float a1 = amp * sin(_WaveTime * w1 + o2), a2 = amp * 0.55 * sin(_WaveTime * w2 + o1 * 1.7);
                float curve = a1 * sin(k1 * x + o1) + a2 * sin(k2 * x + o2);
                float slope = a1 * k1 * cos(k1 * x + o1) + a2 * k2 * cos(k2 * x + o2);
                float d = abs(y - curve) / sqrt(1.0 + slope * slope);
                float core = exp(-d * d / (2.0 * 0.016 * 0.016));
                float halo = exp(-d / 0.06) * 0.45;
                return core + halo;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float x = input.uv.x * _Length;
                float y = (input.uv.y - 0.5) * _Width;
                float rim = _Width * 0.5;

                float3 colour = _ColorA.rgb * Line(x, y, rim * 0.6, 1.6, 2.9, 0.0, 1.1, 2.1, 3.3)
                              + _ColorB.rgb * Line(x, y, rim * 0.5, 2.4, 1.3, 2.1, 0.4, 1.7, 2.9) * 0.8
                              + _ColorC.rgb * Line(x, y, rim * 0.38, 3.2, 1.9, 4.2, 2.7, 2.5, 1.3) * 0.7;

                // The faint centre line the waves weave round.
                float centre = exp(-y * y / (2.0 * 0.012 * 0.012)) + exp(-abs(y) / 0.05) * 0.3;
                colour += _ColorA.rgb * centre * 0.35;

                // Soft swells of light travelling along: a smooth bump every _PulseSpacing, peaking where
                // frac((x - _Phase) / spacing) = 0.5, brightening the waves and glowing softly round the middle.
                float bump = 0.5 - 0.5 * cos(TWO_PI * (x - _Phase) / _PulseSpacing);
                bump = bump * bump * bump;
                float bloom = exp(-y * y / (2.0 * 0.14 * 0.14)) * bump;
                colour = colour * (0.55 + 1.2 * bump) + (_ColorA.rgb * 0.6 + 0.25) * bloom * 0.45;

                // Fade in from each end and out toward the strip's sides.
                float ends = saturate(x / 0.5) * saturate((_Length - x) / 0.5);
                float sides = saturate((rim - abs(y)) / (rim * 0.25));
                return half4(colour * ends * sides * _Intensity * input.color.a, 0);
            }
            ENDHLSL
        }
    }
}
