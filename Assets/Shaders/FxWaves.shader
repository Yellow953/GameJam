// Current in a wire, drawn like an oscilloscope: three glowing sine waves (cyan, purple, green) weaving
// round a faint centre line, travelling along the wire, with soft swells of light moving through them.
// Drawn additively over the wire on a strip (a LineRenderer): u runs along it, v across. The script moves
// everything with _Phase (units travelled, signed), so the flow follows the rider and reverses smoothly.
// Both ends fade in so the waves don't start or stop abruptly.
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
        _Phase ("How far the flow has moved (units, signed)", Float) = 0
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
                float _Length, _Width, _Phase, _PulseSpacing, _Intensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            // Glow of one sine wave at this point: a thin bright core and a soft halo around it, by the
            // distance to the curve (corrected for its slope so steep parts aren't thinner).
            // amp: height (units), wavelength (units), drift: how fast it travels relative to the flow,
            // wobble: its own sway over time, offset: where along it starts.
            float Wave(float x, float y, float amp, float wavelength, float drift, float wobble, float offset)
            {
                float k = TWO_PI / wavelength;
                float arg = k * (x - _Phase * drift) + _Time.y * wobble + offset;
                float curve = amp * sin(arg);
                float slope = amp * k * cos(arg);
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

                float3 colour = _ColorA.rgb * Wave(x, y, rim * 0.62, 1.5, 1.0, 1.3, 0.0)
                              + _ColorB.rgb * Wave(x, y, rim * 0.48, 2.3, 0.7, -0.9, 2.1) * 0.8
                              + _ColorC.rgb * Wave(x, y, rim * 0.32, 3.1, 1.3, 0.6, 4.2) * 0.7;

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
