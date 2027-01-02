
Shader "Osaki/OsakiGameEngine/AVRC/Pack"
{
    Properties { _MainTex ("Coverage", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D_float _MainTex;
            // 座標は float で受け渡す。UnityCG の v2f_img は half2 で、Android では 16bit になり画素がずれる
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = UnityObjectToClipPos(p); o.uv = uv; return o; }
            float4 _MainTex_TexelSize;

            float4 frag(V i) : SV_Target
            {
                float2 d = abs(_MainTex_TexelSize.xy);
                float2 pos = floor(i.uv * _MainTex_TexelSize.zw * float2(0.125, 65.0/64.0));
                float tile = floor(pos.y / 65);
                float row = pos.y - tile * 65;
                bool summary = row == 64;
                float y0 = tile * 64 + (summary ? 0 : row) + 0.5;
                float value = 0, bit = 1;
                [unroll] for (int k = 0; k < 8; ++k)
                {
                    float x = (pos.x * 8 + k + 0.5) * d.x;
                    float hit = tex2Dlod(_MainTex, float4(x, y0 * d.y, 0, 0)).a;
                    // 回数の決まったループだけにする。途中で抜ける形は、Android では数え番が整数のビットのまま小数の入れ物に入る
                    if (summary)
                    {
                        [loop] for (int j = 1; j < 64; ++j)
                            hit = max(hit, tex2Dlod(_MainTex, float4(x, (y0 + j) * d.y, 0, 0)).a);
                    }
                    value += step(0.5, hit) * bit;
                    bit *= 2;
                }
                return float4(0, 0, 0, value / 255.0);
            }
            ENDCG
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.15
