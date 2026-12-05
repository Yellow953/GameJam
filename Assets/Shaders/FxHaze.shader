// Heat haze for fans' moving air, as a full-screen pass (a Full Screen Pass renderer feature on the 2D
// renderer): the finished image is redrawn, wobbling inside each powered fan's air column, the wobble
// drifting with the flow and fading toward the column's edges. FanHazeFx fills in the columns every frame
// (up to 4); with none, the image passes through unchanged.
Shader "GameJam/Fx Haze"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Blend Off
        Cull Off

        Pass
        {
            Name "Haze"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            // Per column: x, y = bottom-left corner and z, w = top-right corner, in viewport space (0..1).
            float4 _HazeRect[4];
            // Per column: x, y = flow direction, z = strength 0..1, w = column size in world units (across).
            float4 _HazeFlow[4];
            // Per column: x = length in world units (along), y = flow speed.
            float4 _HazeSize[4];
            float _HazeCount;

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i), b = Hash(i + float2(1, 0)), c = Hash(i + float2(0, 1)), d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float2 offset = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (i >= (int)_HazeCount) break;
                    float4 rect = _HazeRect[i];
                    float2 local = (uv - rect.xy) / max(rect.zw - rect.xy, 1e-5);   // 0..1 inside the column
                    if (any(local < 0) || any(local > 1)) continue;

                    float2 flow = _HazeFlow[i].xy;
                    bool upright = abs(flow.y) > abs(flow.x);
                    float across = upright ? local.x : local.y;
                    float along = upright ? local.y : local.x;
                    if ((upright ? flow.y : flow.x) < 0) along = 1.0 - along;
                    float fade = smoothstep(0.0, 0.3, across) * smoothstep(1.0, 0.7, across) * smoothstep(1.0, 0.8, along) * smoothstep(0.0, 0.05, along);

                    // Noise in world units, drifting with the flow.
                    float2 world = float2(across * _HazeFlow[i].w, along * _HazeSize[i].x);
                    float2 p = world * 1.7 - float2(0, _Time.y * _HazeSize[i].y * 1.7);
                    float2 wobble = float2(Noise(p), Noise(p + 17.3)) - 0.5;
                    if (!upright) wobble = wobble.yx;
                    offset += wobble * 0.009 * fade * _HazeFlow[i].z;
                }
                return SAMPLE_TEXTURE2D(_BlitTexture, sampler_LinearClamp, uv + offset);
            }
            ENDHLSL
        }
    }
}
