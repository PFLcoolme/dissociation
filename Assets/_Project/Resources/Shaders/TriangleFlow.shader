Shader "Dissociation/TriangleFlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _ColorA ("Color A", Color) = (0.04, 0.05, 0.06, 1)
        _ColorB ("Color B", Color) = (0.22, 0.23, 0.26, 1)
        _Speed ("Speed", Float) = 0.32
        _Phase ("Phase", Float) = 0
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
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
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

            sampler2D _MainTex;
            fixed4 _ColorA;
            fixed4 _ColorB;
            float _Speed;
            float _Phase;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = v.texcoord;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 tex = tex2D(_MainTex, i.texcoord);
                float2 uv = i.texcoord;
                float t = _Time.y * _Speed + _Phase;

                // 从直角端到斜边端的静态渐变
                float baseGrad = saturate((uv.x + (1.0 - uv.y)) * 0.9);

                // 两条缓慢错位的波，形成两个颜色交替流动的液体感
                float warp = sin(uv.y * 5.0 + t * 0.8) * 0.16;
                float w1 = 0.5 + 0.5 * sin((uv.x * 2.4 + uv.y * 1.6 + warp) * 6.28318 + t * 1.25);
                float w2 = 0.5 + 0.5 * sin((uv.x * 1.6 - uv.y * 2.4 - warp) * 6.28318 - t * 0.85);
                float flow = saturate(w1 * 0.62 + w2 * 0.38);
                float mixValue = saturate(baseGrad * 0.55 + flow * 0.45);

                fixed3 color = lerp(_ColorA.rgb, _ColorB.rgb, mixValue);

                // 缓慢扫过的斜向高光，避免大面积纯色显得死板
                float sheen = pow(saturate(0.5 + 0.5 * sin((uv.x + uv.y) * 7.0 - t * 1.6)), 5.0) * 0.07;
                color = saturate(color + sheen);

                fixed4 outColor = fixed4(color, tex.a);
                outColor *= i.color;
                return outColor;
            }
            ENDCG
        }
    }
}
