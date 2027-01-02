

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
        // 2番: 撮影板(横に _Grid.z マス)に撮れたマスだけを、表のマスへ写す(AvatarRecorder.FlushShot)。_Slot[並び]=表のマス、-1 は空き。ほかのマスは書かない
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
            float _Soft; // 顔の大写し(撮影板の 0〜3 番 = 2×2 マス)の、上と左右の縁を消す幅。0 = 消さない
            float soft(float2 at)
            {
                float2 e = float2(min(at.x, 1.0 - at.x), at.y);
                return _Soft > 0.0 ? smoothstep(0.0, _Soft, e.x) * smoothstep(0.0, _Soft, e.y) : 1.0;
            }
            float4 frag(V i) : SV_Target
            {
                float2 at = float2(i.uv.x, 1.0 - i.uv.y) * _Grid.xy, cell = floor(at), p = at - cell;
                float id = cell.y * _Grid.x + cell.x, slot = -1.0;
                [unroll] for (int n = 0; n < 8; ++n) if (abs(_Slot[n] - id) < 0.5) slot = n;
                clip(slot);
                float low = floor(slot * 0.5 + 0.25);
                return tex2Dlod(_MainTex, float4((slot + p.x) / _Grid.z, 1.0 - p.y, 0, 0)) * soft((float2(slot - low * 2.0, low) + p) * 0.5);
            }
            ENDCG
        }
        // 3番: 靴の底をマスの上から .816 に合わせるために、絵を上へ動かす画素の数を測る(AvatarRecorder.Ground)。1 画素の板へ、128 を足して書く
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
            float4 _Sole; // xy=足の幅(0〜1)、z=1 マスの画素
            // 0 番のマスの足の幅の中で、マスの 1/64 の長さだけ続けて体が在る、一番下の行が底(髪の先や細い物を足と間違えない)。
            // 下げるのはマスの 1/8 まで(足の先の骨が、靴の底よりずっと下に在る体がある。実測 .07)、上げるのは 1/64 まで(靴より下へ垂れた裾や尾で、体を持ち上げない)。越えた時・見つからない時は 0
            float lift()
            {
                float n = _Sole.z, goal = floor(n * 0.816 + 0.5), most = floor(n / 8.0), from = floor(_Sole.x * n);
                float high = n - goal + most + 1.0, wide = ceil(_Sole.y * n) - from, down = -1.0;
                [loop] for (int r = 0; r < (int)high && down < 0.0; ++r)
                {
                    float run = 0.0;
                    [loop] for (int c = 0; c < (int)wide && down < 0.0; ++c)
                    {
                        float a = tex2Dlod(_MainTex, float4((from + c + 0.5) / (n * _Grid.x), 1.0 - (n - r - 0.5) / (n * _Grid.y), 0, 0)).a;
                        run = a + 0.000001 < 100.0 / 255.0 ? 0.0 : run + 1.0;
                        if (run >= n / 64.0) down = r;
                    }
                }
                float move = n - down - goal;
                return move > n / 64.0 ? 0.0 : move; // 探すのは 1/8 上まで。見つからない時の move は 1/64 より大きい
            }
            float4 frag(V i) : SV_Target { return float4((lift() + 128.0) / 255.0, 0, 0, 1); }
            ENDCG
        }
        // 4番: _Slot のマスを、3 番の数(_Lift)だけ上へ動かして撮影板へ写す(表へ戻すのは 2 番)。マスの外からは写さない
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D_float _MainTex;
            sampler2D_float _Lift;
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float4 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = UnityObjectToClipPos(p); o.uv = uv; return o; }
            float _Slot[8];
            float4 _Grid;
            float4 _Sole;
            float4 frag(V i) : SV_Target
            {
                float x = i.uv.x * _Grid.z, slot = floor(x), cell = max(_Slot[(int)(slot + 0.5)], 0.0), row = floor((cell + 0.5) / _Grid.x);
                float y = 1.0 - i.uv.y + (floor(tex2Dlod(_Lift, float4(0.5, 0.5, 0, 0)).r * 255.0 + 0.5) - 128.0) / _Sole.z;
                float4 c = tex2Dlod(_MainTex, float4((cell - row * _Grid.x + x - slot) / _Grid.x, 1.0 - (row + y) / _Grid.y, 0, 0));
                return y < 0.0 || y >= 1.0 ? float4(0, 0, 0, 0) : c;
            }
            ENDCG
        }
        // 5番: 顔の枠を何倍にすれば、頭のまわりが収まるかを測る(AvatarRecorder.AskHead)。撮影板の一番後ろの枠に、顔の枠の 2 倍の広さ(下の端は同じ)で写してある。1 画素の板へ、64 を掛けて書く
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
            // 頭の骨より上(枠の下の端から、枠の半分の .52 倍より上)だけを見る。肩と胸が枠で切れるのは、はみ出しに数えない。
            // 枠の縁を越えた体が無ければ 1。在れば、縁との間に 8% の空きが残る大きさ
            float need()
            {
                float2 far = float2(0.0, 0.0);
                [loop] for (int y = 0; y < 96; ++y)
                [loop] for (int x = 0; x < 96; ++x)
                {
                    float2 at = (float2(x, y) + 0.5) / 96.0; // 左下から
                    float2 pos = float2(abs(at.x - 0.5), at.y) * 4.0; // 顔の枠の半分を 1 とした、真ん中からの横と、下の端からの高さ
                    float a = tex2Dlod(_MainTex, float4((_Grid.z - 1.0 + at.x) / _Grid.z, at.y, 0, 0)).a;
                    if (pos.y > 0.52 && a >= 100.0 / 255.0) far = max(far, pos);
                }
                return far.x > 1.0 || far.y > 2.0 ? max(far.x, far.y * 0.5) / 0.92 : 1.0;
            }
            float4 frag(V i) : SV_Target { return float4(min(ceil(need() * 64.0), 255.0) / 255.0, 0, 0, 1); }
            ENDCG
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.12
