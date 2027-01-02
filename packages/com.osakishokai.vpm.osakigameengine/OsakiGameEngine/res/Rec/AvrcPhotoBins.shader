Shader "Osaki/OsakiGameEngine/AVRC/PhotoBins"
{
    Properties { _MainTex ("Atlas", 2D) = "black" {} }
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
            float4 frag(V i) : SV_Target
            {

                float row = floor(i.uv.y * 256.0);
                float4 cut = (floor(i.uv.x * 32.0) * 4.0 + float4(0,1,2,3)) / 128.0;
                float4 bins = 0.0;
                [loop] for (int x = 0; x < 256; ++x)
                {
                    float2 cell = float2(x, row);
                    float2 offset = (frac((cell.yx * 37.0 + cell * 13.0) / 127.0) * 126.0 + 0.5) / 127.0;
                    float4 c = tex2Dlod(_MainTex, float4((cell + offset) / 256.0, 0, 0));
                    #ifdef UNITY_COLORSPACE_GAMMA
                        c.rgb = GammaToLinearSpace(c.rgb);
                    #endif
                    float y = dot(c.rgb, float3(0.2126, 0.7152, 0.0722));
                    bins += step(0.98, c.a) * step(cut, y.xxxx);
                }
                return bins;
            }
            ENDCG
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.11
