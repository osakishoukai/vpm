
Shader "Osaki/VPM/DrinkBase/MatCapMetal"
{
    Properties
    {
        _MatCap ("MatCap", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("描く面 (薄い板は Off = 両面)", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull [_Cull]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MatCap; float4 _Color;
            struct v2f { float4 pos : SV_POSITION; float3 nW : TEXCOORD0; float3 wP : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            float3 ViewBasisNormal(float3 nW, float3 wP)
            {
                float3 v = normalize(_WorldSpaceCameraPos - wP);
                float3 up = normalize(float3(0, 1, 0) - v * v.y);
                float3 right = normalize(cross(v, up));
                return float3(dot(right, nW), dot(up, nW), dot(v, nW));
            }
            v2f vert(appdata_base v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.nW = UnityObjectToWorldNormal(v.normal);
                o.wP = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = ViewBasisNormal(normalize(i.nW), i.wP) * (facing > 0 ? 1 : -1);

                float3 e = float3(0, 0, -1);
                float3 r = reflect(e, n);
                float m = 2.0 * sqrt(r.x * r.x + r.y * r.y + (r.z + 1) * (r.z + 1));
                float2 uv = r.xy / m + 0.5;
                return tex2D(_MatCap, uv) * _Color;
            }
            ENDCG
        }
    }

    FallBack "VertexLit"
}
