

Shader "Osaki/OsakiGameEngine/AVRC/Coverage"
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
            float4 _StepUV; // xy=板の 1 画素、z=1 点に当たる画素の数(1 辺。512 で 8、384 で 6、256 で 4)
            float4 frag(V i) : SV_Target
            {

                float2 d = _StepUV.xy;
                float sum = 0;
                float n = _StepUV.z, mid = (n - 1.0) * 0.5;
                for (int y = 0; y < (int)n; ++y)
                for (int x = 0; x < (int)n; ++x)
                    sum += tex2Dlod(_MainTex, float4(i.uv + (float2(x,y) - mid) * d, 0, 0)).a;
                float solid = step(100.0 / 255.0, sum / (n * n) + 0.000001);
                return solid.xxxx;
            }
            ENDCG
        }
        // 1番: 撮れなかったマスを撮れたマスで埋める(AvatarRecorder.Fill)。_From[マス]=写す元のマス。マスは左上から右へ
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D_float _MainTex;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = UnityObjectToClipPos(p); o.uv = uv; return o; }
            float _From[128];
            float4 _Grid;
            float4 frag(V i) : SV_Target
            {
                float2 at = floor(float2(i.uv.x, 1.0 - i.uv.y) * _Grid.xy);
                float from = _From[(int)(at.y * _Grid.x + at.x + 0.5)];
                float row = floor((from + 0.5) / _Grid.x);
                float2 move = float2(from - row * _Grid.x - at.x, at.y - row) / _Grid.xy;
                return tex2Dlod(_MainTex, float4(i.uv + move, 0, 0));
            }
            ENDCG
        }
        // 2番: 代役の絵を、撮った板と同じ形(8×8 マス・背景の黒に重ねた色)にして写す(AvatarRecorder.StandIn)。_Grid.z = 代役の絵の段の数
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D_float _MainTex;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = UnityObjectToClipPos(p); o.uv = uv; return o; }
            float4 _Grid;
            float4 frag(V i) : SV_Target
            {
                float4 sum = 0;
                [unroll] for (int n = 0; n < 4; ++n) // 板のマス(_Grid.w 画素)が代役の絵より小さい時は 4 点をならす。同じなら画素がそのまま写る
                {
                    float2 at = i.uv + (float2(n % 2, n / 2) - 0.5) / (_Grid.xy * _Grid.w * 2.0);
                    at.y = 1.0 - (1.0 - at.y) * _Grid.y / _Grid.z;
                    float4 c = at.y < 0.0 ? 0.0 : tex2Dlod(_MainTex, float4(at, 0, 0));
                    c.rgb = GammaToLinearSpace(c.rgb); // 絵は sRGB の数のまま入っている。板はリニアで書く
                    sum += float4(c.rgb * c.a, c.a) * 0.25;
                }
                return sum;
            }
            ENDCG
        }
        // 3番: 撮影板(横に _Grid.z マス)に撮れたマスだけを、表のマスへ写す(AvatarRecorder.FlushShot)。_Slot[並び]=表のマス、-1 は空き。ほかのマスは書かない
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D_float _MainTex;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = UnityObjectToClipPos(p); o.uv = uv; return o; }
            float _Slot[8];
            float4 _Grid;
            float4 frag(V i) : SV_Target
            {
                float2 at = float2(i.uv.x, 1.0 - i.uv.y) * _Grid.xy, cell = floor(at), p = at - cell;
                float id = cell.y * _Grid.x + cell.x, slot = -1.0;
                [unroll] for (int n = 0; n < 8; ++n) if (abs(_Slot[n] - id) < 0.5) slot = n;
                clip(slot);
                return tex2Dlod(_MainTex, float4((slot + p.x) / _Grid.z, 1.0 - p.y, 0, 0));
            }
            ENDCG
        }
    }
}

