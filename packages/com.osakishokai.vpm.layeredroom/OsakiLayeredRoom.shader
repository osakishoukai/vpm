// 窓の奥の部屋を「層の絵」で見せる(多層の視差。切り絵の書き割り)。窓の板 1 枚に貼る。
// 層ごとに「窓から何 m 奥か」を決め、視線をその奥の面まで延ばした所の絵を引く(平面の厳密な交点)。
// 手前の層まで順に重ね(アルファで切る)、一番奥は不透明の壁。歩くと手前の什器ほど大きく動き、奥の壁はゆっくり動く。
// 層の絵: 同じ縦横比で 4 枚。透過の層は Alpha Is Transparency、全部 Wrap = Clamp。
// 広げ(_LayerN_Scale)の目安 = (見る距離 + 奥行き) / 見る距離。既定は 1.8m から見る店の窓。層の外は透明(奥の壁だけ端を伸ばす)。
// 板の UV は、絵のどこを窓が切り取るか(実寸の縦横比に合わせる。1 枚の絵を 3.6m 幅とすると、幅 1.2m の窓は u を 1/3 だけ使う)。
// 板の向きは UV と位置の微分から取るので、接線は要らない。1 パス・テクスチャ 4 枚で PC/Quest 両方。焼きには奥の壁の絵だけを渡す(発光は入れない)。
Shader "Osaki/VPM/LayeredRoom"
{
    Properties
    {
        [HideInInspector] _MainTex ("(予備。落ちた時の絵)", 2D) = "white" {}
        [Header(Far wall (opaque))]
        _Layer0 ("0 奥の壁(不透明)", 2D) = "white" {}
        _Layer0_Depth ("0 奥行き(m)", Float) = 1.0
        _Layer0_Scale ("0 広げ(横,縦の倍)", Vector) = (1.6, 1.6, 0, 0)
        [Header(Layer 1 (cutout))]
        _Layer1 ("1 奥の什器(透過)", 2D) = "black" {}
        _Layer1_Depth ("1 奥行き(m)", Float) = 0.7
        _Layer1_Scale ("1 広げ(横,縦の倍)", Vector) = (1.4, 1.4, 0, 0)
        [Header(Layer 2 (cutout))]
        _Layer2 ("2 中の什器(透過)", 2D) = "black" {}
        _Layer2_Depth ("2 奥行き(m)", Float) = 0.4
        _Layer2_Scale ("2 広げ(横,縦の倍)", Vector) = (1.22, 1.22, 0, 0)
        [Header(Layer 3 (cutout))]
        _Layer3 ("3 手前(透過)", 2D) = "black" {}
        _Layer3_Depth ("3 奥行き(m)", Float) = 0.05
        _Layer3_Scale ("3 広げ(横,縦の倍)", Vector) = (1.03, 1.03, 0, 0)
        [Header(Look)]
        _Color ("色", Color) = (1, 1, 1, 1)
        _Fog ("奥ほど霞む(0=無し)", Range(0, 1)) = 0.15
        _FogColor ("霞の色", Color) = (1, 0.9, 0.88, 1)
        _Emission ("自発光(暗い所でも見える)", Range(0, 1)) = 0.55
        _Glass ("ガラスの映り込み", Range(0, 0.5)) = 0.06
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 200
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _Layer0, _Layer1, _Layer2, _Layer3;
            float _Layer0_Depth, _Layer1_Depth, _Layer2_Depth, _Layer3_Depth;
            float4 _Layer0_Scale, _Layer1_Scale, _Layer2_Scale, _Layer3_Scale;
            fixed4 _Color, _FogColor;
            half _Fog, _Emission, _Glass;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 wpos : TEXCOORD1;
                float3 wnrm : TEXCOORD2;
                UNITY_FOG_COORDS(3)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wnrm = UnityObjectToWorldNormal(v.normal);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            // 視線を板から depth m 奥の面まで延ばした所の UV(中心 0.5 から scale 倍に広げた絵)
            float2 LayerUV(float2 uv, float2 duvPerDepth, float depth, float4 scale)
            {
                float2 p = uv + duvPerDepth * depth;          // 奥の面での位置(板の UV 単位)
                return (p - 0.5) / scale.xy + 0.5;
            }

            fixed4 Cut(sampler2D t, float2 u)
            {
                fixed4 c = tex2D(t, u);
                c.a *= all(u == saturate(u));                // 層の外は透明
                return c;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);   // Quest の両目で別の目の位置を使う(無いと左右が同じ絵になる)
                float2 uv = i.uv;
                float3 p = i.wpos;
                // 板の u・v 方向の長さ(m / UV 1)を微分から出す
                float3 dpx = ddx(p), dpy = ddy(p);
                float2 dux = ddx(uv), duy = ddy(uv);
                float det = dux.x * duy.y - dux.y * duy.x;
                det = abs(det) > 1e-12 ? det : 1e-12;
                float3 tu = (duy.y * dpx - dux.y * dpy) / det;
                float3 tv = (dux.x * dpy - duy.x * dpx) / det;
                float3 nIn = normalize(cross(tu, tv));
                float3 d = normalize(p - _WorldSpaceCameraPos);
                if (dot(nIn, d) < 0) nIn = -nIn;              // 奥へ向ける
                float dn = max(dot(d, nIn), 0.05);           // 真横から覗いた時の発散を止める
                // 奥へ 1 m 進むあいだに UV がどれだけ動くか
                float2 duvPerDepth = float2(dot(d, tu) / max(dot(tu, tu), 1e-8), dot(d, tv) / max(dot(tv, tv), 1e-8)) / dn;

                // 奥の壁: 端は伸ばす(clamp)
                float2 uv0 = saturate(LayerUV(uv, duvPerDepth, _Layer0_Depth, _Layer0_Scale));
                fixed3 col = tex2D(_Layer0, uv0).rgb;
                col = lerp(col, _FogColor.rgb, _Fog);
                // 奥から手前へ重ねる
                fixed4 c1 = Cut(_Layer1, LayerUV(uv, duvPerDepth, _Layer1_Depth, _Layer1_Scale));
                col = lerp(col, lerp(c1.rgb, _FogColor.rgb, _Fog * 0.66), c1.a);
                fixed4 c2 = Cut(_Layer2, LayerUV(uv, duvPerDepth, _Layer2_Depth, _Layer2_Scale));
                col = lerp(col, lerp(c2.rgb, _FogColor.rgb, _Fog * 0.33), c2.a);
                fixed4 c3 = Cut(_Layer3, LayerUV(uv, duvPerDepth, _Layer3_Depth, _Layer3_Scale));
                col = lerp(col, c3.rgb, c3.a);

                col *= _Color.rgb;
                // 灯り: 部屋の中は自分で光っている(_Emission)+ 外の光が窓に当たる分
                half3 wn = normalize(i.wnrm);
                half ndl = saturate(dot(wn, _WorldSpaceLightPos0.xyz));
                half3 lit = min(ShadeSH9(half4(wn, 1)) + _LightColor0.rgb * ndl, 1);   // 日の当たる店先でも部屋の中は白く飛ばない
                col = col * lerp(lit, 1, _Emission);
                // ガラスの映り込み(斜めほど強い。フレネルの近似)
                half fr = pow(1 - saturate(dn), 4);
                col = lerp(col, ShadeSH9(half4(reflect(d, -nIn), 1)), saturate(_Glass + fr * 0.4));
                fixed4 o = fixed4(col, 1);
                UNITY_APPLY_FOG(i.fogCoord, o);
                return o;
            }
            ENDCG
        }
        // 焼き: 奥の壁の絵を正面のまま(発光は入れない)
        Pass
        {
            Tags { "LightMode" = "Meta" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert_meta
            #pragma fragment frag_meta
            #include "UnityCG.cginc"
            #include "UnityMetaPass.cginc"
            sampler2D _Layer0;
            fixed4 _Color;
            struct v2m { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2m vert_meta(appdata_full v)
            {
                v2m o;
                o.pos = UnityMetaVertexPosition(v.vertex, v.texcoord1.xy, v.texcoord2.xy, unity_LightmapST, unity_DynamicLightmapST);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag_meta(v2m i) : SV_Target
            {
                UnityMetaInput m;
                UNITY_INITIALIZE_OUTPUT(UnityMetaInput, m);
                m.Albedo = tex2D(_Layer0, i.uv).rgb * _Color.rgb;
                m.Emission = 0;
                return UnityMetaFragment(m);
            }
            ENDCG
        }
    }
    FallBack "Legacy Shaders/VertexLit"
}
