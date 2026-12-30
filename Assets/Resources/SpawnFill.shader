// Sprite'ın yalnızca kenar çizgisini çizer, içini aşağıdan yukarıya _FillY yüksekliğine kadar doldurur.
Shader "Custom/SpawnFill"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _LineColor ("Line Color", Color) = (1,1,1,1)
        _FillColor ("Fill Color", Color) = (1,1,1,0.6)
        _FillY ("Fill Height (world Y)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _LineColor;
            fixed4 _FillColor;
            float _FillY;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float worldY : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.worldY = mul(unity_ObjectToWorld, v.vertex).y;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                clip(tex2D(_MainTex, i.uv).a - 0.5);

                // Dört komşudan biri boşsa bu piksel kenardadır.
                float2 px = _MainTex_TexelSize.xy;
                float neighbours = min(
                    min(tex2D(_MainTex, i.uv + float2(px.x, 0)).a, tex2D(_MainTex, i.uv - float2(px.x, 0)).a),
                    min(tex2D(_MainTex, i.uv + float2(0, px.y)).a, tex2D(_MainTex, i.uv - float2(0, px.y)).a));
                if (neighbours < 0.5) return _LineColor;

                clip(_FillY - i.worldY);
                return _FillColor;
            }
            ENDCG
        }
    }
}
