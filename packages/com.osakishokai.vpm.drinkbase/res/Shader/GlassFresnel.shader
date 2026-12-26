

Shader "Osaki/VPM/DrinkBase/GlassFresnel"
{
    Properties
    {
        _MatCap ("MatCap", 2D) = "white" {}
        _Color ("Tint (a = 正面の不透明さ)", Color) = (0.9,0.95,1,0.08)
        _Refl ("映り込みの強さ", Range(0,2)) = 1
        _Liquid ("液(1)", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        { Tags { "LightMode"="ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #ifndef LIGHTPROBE_SH
                #define LIGHTPROBE_SH 1   // まとめて描いた時も個体ごとの光プローブを使う(無いと全部が先頭の物の明るさになる)
            #endif
            #include "UnityCG.cginc"
            sampler2D _MatCap; float4 _Color; float _Refl, _Liquid;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 nW : TEXCOORD0; float3 wP : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            float3 ViewBasisNormal(float3 nW, float3 wP)
            {
                float3 v = normalize(_WorldSpaceCameraPos - wP);
                float3 up = normalize(float3(0, 1, 0) - v * v.y);
                float3 right = normalize(cross(v, up));
                return float3(dot(right, nW), dot(up, nW), dot(v, nW));
            }
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.nW = UnityObjectToWorldNormal(v.normal);
                o.wP = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = ViewBasisNormal(normalize(i.nW), i.wP);
                float3 e = float3(0, 0, -1);
                float3 r = reflect(e, n);
                float m = 2.0 * sqrt(r.x * r.x + r.y * r.y + (r.z + 1) * (r.z + 1));
                float3 refl = tex2D(_MatCap, r.xy / m + 0.5).rgb;
                float ndv = saturate(dot(n, -e));
                float fres = 0.04 + 0.96 * pow(1 - ndv, 4);
                float3 amb = max(ShadeSH9(float4(0, 1, 0, 1)), 0.35);
                if (_Liquid > 0.5)
                {

                    float3 body = _Color.rgb * lerp(0.55, 1.15, pow(ndv, 0.7)) * amb;
                    float a = lerp(_Color.a, 1, 1 - ndv);
                    return float4(body * a + refl * fres * _Refl * 0.6, a);
                }
                float a = saturate(_Color.a + fres * 0.7);
                float3 c = _Color.rgb * _Color.a * amb + refl * fres * _Refl;
                return float4(c, a);
            }
            ENDCG
        }
    }
}
