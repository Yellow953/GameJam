// A circle wipe for the screen (on a full-screen UI image): black everywhere except a circle in the middle
// of radius _Radius (1 = the screen's height). _Aspect is the screen's width / height.
Shader "GameJam/Fx Iris"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture (unused)", 2D) = "white" {}
        _Radius ("Radius", Float) = 0
        _Aspect ("Aspect", Float) = 1.777
    }
    SubShader
    {
        Tags { "Queue" = "Overlay" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float _Radius, _Aspect;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float d = length((i.uv - 0.5) * float2(_Aspect, 1.0));
                float outside = smoothstep(_Radius - 0.01, _Radius + 0.01, d);
                return fixed4(0, 0, 0, outside);
            }
            ENDCG
        }
    }
}
