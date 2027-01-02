Shader "Osaki/OsakiGameEngine/AVRC/PhotoMeter"
{
    Properties { _MainTex ("Bins", 2D) = "black" {} }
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
            float4 total(float group)
            {
                float4 sum = 0;
                [loop] for (int y = 0; y < 256; ++y)
                    sum += tex2Dlod(_MainTex, float4((group + 0.5)/32.0, (y + 0.5)/256.0, 0, 0));
                return sum;
            }
            float4 frag(V i) : SV_Target
            {
                float4 bins = total(0.0);
                float count = bins.r;
                if (count < 32.0) return float4(1,0,0,1);
                float rank = floor(count * 0.05) + 1.0;
                float group = 0.0;
                [loop] for (int jump = 16; jump > 0; jump /= 2)
                {
                    float4 next = total(group + jump);
                    if (next.r >= rank) { group += jump; bins = next; }
                }
                float p95 = (4.0 * group + dot(step(rank.xxx, bins.gba), float3(1,1,1)) + 0.5) / 128.0;

                float gain = clamp(0.94 / p95, 1.0, 4.0);
                return float4(gain, p95, count / 65536.0, 1.0);
            }
            ENDCG
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
