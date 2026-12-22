// Amplia o mundo por qualquer fator sem borrar: o interior de cada pixel de arte fica solido e so a borda (1 pixel de tela) e suavizada.
Shader "Solverde/PixelNitido"
{
    Properties { [PerRendererData] _MainTex ("Mundo", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Opaque" }
        Cull Off ZWrite Off ZTest Always Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            float4 frag (v2f i) : SV_Target
            {
                float2 texel = i.uv * _MainTex_TexelSize.zw, seam = floor(texel + 0.5), width = max(fwidth(texel), 1e-5);
                texel = seam + clamp((texel - seam) / width, -0.5, 0.5);
                return float4(tex2D(_MainTex, texel * _MainTex_TexelSize.xy).rgb, 1);
            }
            ENDCG
        }
    }
}
