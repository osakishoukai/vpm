

Shader "Osaki/VPM/DrinkBase/MatCapLabel"
{
    Properties
    {
        _MainTex ("ラベルの絵", 2D) = "white" {}
        _MatCap ("MatCap", 2D) = "white" {}
        _Metal ("金属の強さ (0 = 紙, 1 = 箔)", Range(0, 1)) = 0.85
        _Bright ("明るさ", Range(0.5, 2)) = 1.15
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _MainTex, _MatCap; float4 _MainTex_ST; float _Metal, _Bright;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 nW : TEXCOORD1; float3 wP : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            float3 ViewBasisNormal(float3 nW, float3 wP)
            {
                float3 v = normalize(_WorldSpaceCameraPos - wP);
                float3 up = normalize(float3(0, 1, 0) - v * v.y);
                float3 right = normalize(cross(v, up));
                return float3(dot(right, nW), dot(up, nW), dot(v, nW));
            }
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.nW = UnityObjectToWorldNormal(v.normal);
                o.wP = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = ViewBasisNormal(normalize(i.nW), i.wP) * (facing > 0 ? 1 : -1);
                float3 r = reflect(float3(0, 0, -1), n);
                float m = 2.0 * sqrt(r.x * r.x + r.y * r.y + (r.z + 1) * (r.z + 1));
                float3 cap = tex2D(_MatCap, r.xy / m + 0.5).rgb;
                float4 c = tex2D(_MainTex, i.uv);

                float3 paper = c.rgb * (0.55 + 0.45 * saturate(n.y * 0.5 + 0.7));
                return float4(lerp(paper, c.rgb * cap * _Bright, _Metal), 1);
            }
            ENDCG
        }
    }
    FallBack "VertexLit"
}
