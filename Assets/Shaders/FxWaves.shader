// A wire drawn like an oscilloscope: three glowing lines (cyan, purple, green) round a faint centre line,
// each bending like a plucked string (two sine shapes in place, swelling and shrinking at different
// rates, so the line flexes rather than scrolls), with soft swells of light drifting along through them.
// Drawn additively on a strip (a LineRenderer): u runs along it, v across. The script drives the bending
// with _WaveTime and the swells with _Phase (units travelled, signed), so it can slow both down when
// nobody's on the wire. Near each end the bending dies away so every line pinches into one point, where a
// small glowing node sits; the strip runs _Margin past each end to leave room for it. When a player catches
// or leaves the wire the script sets _Bounce (how far it's flexed right now, signed) and _BounceAt (where
// along it): the whole wire bends that far at that point, pinned at its ends, like a springy rope.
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
        _WaveHeight ("Half the height the lines bend within (world units)", Float) = 0.375
        _Bounce ("How far the wire is flexed right now (world units, signed; set by script)", Float) = 0
        _BounceAt ("Where along the wire it's flexed (world units)", Float) = 0
        _Margin ("How far the strip runs past each end of the wire (world units)", Float) = 0.25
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
                float _Length, _Width, _WaveHeight, _Bounce, _BounceAt, _Margin, _Phase, _WaveTime, _PulseSpacing, _Intensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // 1 along the middle of the wire, easing to 0 at both ends: the lines' bending is scaled by it so
            // they all pinch into the end points.
            float Envelope(float x)
            {
                float taper = min(1.2, _Length * 0.35);
                return smoothstep(0.0, taper, x) * smoothstep(0.0, taper, _Length - x);
            }

            // Height of one bending line: two sine shapes that stay in place (wavelengths l1, l2 in units,
            // offsets o1, o2) with heights swinging back and forth at rates w1, w2 - a vibrating string, not a
            // moving one - pinched at the ends.
            float Curve(float x, float amp, float l1, float l2, float o1, float o2, float w1, float w2)
            {
                float a1 = amp * sin(_WaveTime * w1 + o2), a2 = amp * 0.55 * sin(_WaveTime * w2 + o1 * 1.7);
                return (a1 * sin(TWO_PI / l1 * x + o1) + a2 * sin(TWO_PI / l2 * x + o2)) * Envelope(x);
            }

            // Glow of one line at this point: a thin bright core and a soft halo, by the distance to the curve
            // (corrected for its slope so steep parts aren't thinner).
            float Line(float x, float y, float amp, float l1, float l2, float o1, float o2, float w1, float w2)
            {
                const float e = 0.01;
                float curve = Curve(x, amp, l1, l2, o1, o2, w1, w2);
                float slope = (Curve(x + e, amp, l1, l2, o1, o2, w1, w2) - Curve(x - e, amp, l1, l2, o1, o2, w1, w2)) / (2.0 * e);
                float d = abs(y - curve) / sqrt(1.0 + slope * slope);
                float core = exp(-d * d / (2.0 * 0.016 * 0.016));
                float halo = exp(-d / 0.06) * 0.45;
                return core + halo;
            }

            // A small glowing node at an end point.
            float Node(float2 p)
            {
                float r = length(p);
                return exp(-r * r / (2.0 * 0.045 * 0.045)) * 1.4 + exp(-r / 0.065) * 0.5;
            }

            // How much of the flex each point along the wire gets: none at the ends, all of it at _BounceAt.
            float BounceShape(float x)
            {
                float p = clamp(_BounceAt, 0.3, _Length - 0.3);
                float s = saturate(x < p ? x / p : (_Length - x) / (_Length - p));
                return sin(s * HALF_PI);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float x = input.uv.x * (_Length + 2.0 * _Margin) - _Margin; // 0 and _Length are the wire's ends
                float across = (input.uv.y - 0.5) * _Width;   // across the strip
                float y = across - _Bounce * BounceShape(x);  // across the (possibly flexed) wire
                float rim = _WaveHeight;

                float3 colour = _ColorA.rgb * Line(x, y, rim * 0.6, 1.6, 2.9, 0.0, 1.1, 2.1, 3.3)
                              + _ColorB.rgb * Line(x, y, rim * 0.5, 2.4, 1.3, 2.1, 0.4, 1.7, 2.9) * 0.8
                              + _ColorC.rgb * Line(x, y, rim * 0.38, 3.2, 1.9, 4.2, 2.7, 2.5, 1.3) * 0.7;

                // The faint centre line the waves weave round.
                float centre = exp(-y * y / (2.0 * 0.012 * 0.012)) + exp(-abs(y) / 0.05) * 0.3;
                colour += _ColorA.rgb * centre * 0.35;

                // Light flowing along: two soft waves of brightness of different sizes moving at different
                // speeds, so where they meet keeps changing - it shimmers along rather than sliding as a fixed
                // blob - plus a slight flicker in place. Wide and faint across, with no edges to see. The
                // first wave peaks where frac((x - _Phase) / spacing) = 0.5 (WireFx times its sparks on that).
                float flowA = 0.5 - 0.5 * cos(TWO_PI * (x - _Phase) / _PulseSpacing);
                float flowB = 0.5 - 0.5 * cos(TWO_PI * (x - _Phase * 1.6) / (_PulseSpacing * 0.62) + 1.3);
                float flicker = 0.85 + 0.15 * sin(_WaveTime * 7.0 + x * 2.3);
                float light = (flowA * 0.6 + flowB * 0.4) * flicker;
                light *= light;
                float glow = exp(-y * y / (2.0 * 0.2 * 0.2)) * light;
                colour = colour * (0.6 + 0.9 * light) + (_ColorA.rgb * 0.5 + 0.2) * glow * 0.22 * Envelope(x);

                // The lines stop at the end points (softened a touch, under the nodes); the nodes sit on top.
                float inside = saturate((x + 0.03) / 0.06) * saturate((_Length - x + 0.03) / 0.06);
                float sides = smoothstep(0.0, rim * 0.5, rim - abs(y));
                colour = colour * inside * sides
                       + (_ColorA.rgb * 0.5 + 0.6) * (Node(float2(x, y)) + Node(float2(x - _Length, y)));
                // Everything dies away before the strip's own edges, so its rectangle never shows.
                float strip = smoothstep(0.0, _Margin * 0.7, x + _Margin) * smoothstep(0.0, _Margin * 0.7, _Length + _Margin - x)
                            * smoothstep(0.0, 0.1, _Width * 0.5 - abs(across));
                return half4(colour * strip * _Intensity * input.color.a, 0);
            }
            ENDHLSL
        }
    }
}
