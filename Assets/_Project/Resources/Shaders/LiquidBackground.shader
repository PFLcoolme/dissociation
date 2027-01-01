Shader "Dissociation/LiquidBackground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            fixed4 _Color;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 uv = i.texcoord;
                float2 p = uv * float2(2.4, 1.35);
                float t = _Time.y * 0.05;

                float n1 = valueNoise(p + float2(t, -t * 0.7));
                float n2 = valueNoise(p * 1.8 + float2(n1, -n1) * 1.5 + float2(-t * 0.8, t));
                float liquid = valueNoise(p * 2.6 + float2(n2, n1) * 1.4 + float2(t * 0.4, -t * 0.5));

                float band = smoothstep(0.26, 0.82, liquid);

                float3 top = float3(0.985, 0.988, 0.992);
                float3 bottom = float3(0.922, 0.932, 0.948);
                float3 color = lerp(top, bottom, uv.y);
                color = lerp(color, color - float3(0.052, 0.050, 0.042), band * 0.55);

                float vein = pow(1.0 - abs(liquid - 0.5) * 2.0, 8.0);
                color -= vein * float3(0.020, 0.019, 0.016);

                float grain = frac(sin(dot(uv, float2(12.9898, 78.233))) * 43758.5453) - 0.5;
                color += grain * 0.006;

                float distanceToCenter = distance(uv, float2(0.5, 0.5));
                float vignette = 1.0 - smoothstep(0.35, 0.95, distanceToCenter);
                color -= vignette * 0.018;

                return fixed4(color, 1.0) * i.color;
            }
            ENDCG
        }
    }
}
