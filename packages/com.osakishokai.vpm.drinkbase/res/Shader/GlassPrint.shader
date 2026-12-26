

Shader "Osaki/VPM/DrinkBase/GlassPrint"
{
    Properties
    {
        _MainTex ("柄 (RGBA)", 2D) = "white" {}
        _Color ("色", Color) = (1, 1, 1, 1)
        _Cutoff ("抜く境 (α)", Range(0, 1)) = 0.5
        _Wrap ("裏側の明るさ", Range(0, 1)) = 0.6
        _Gloss ("つや", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            sampler2D _MainTex; float4 _MainTex_ST; fixed4 _Color; float _Cutoff, _Wrap, _Gloss;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 n : TEXCOORD1; float3 pW : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(v2f, o); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.pW = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag(v2f i, float facing : VFACE) : SV_Target
            {
                // まとめて描いた時も個体ごとの光プローブを使う(無いと全部が先頭の物の明るさになる)
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                fixed4 t = tex2D(_MainTex, i.uv) * _Color;
                clip(t.a - _Cutoff);
                float3 n = normalize(i.n) * (facing > 0 ? 1 : -1);
                float3 l = _WorldSpaceLightPos0.w > 0.5 || dot(_WorldSpaceLightPos0.xyz, _WorldSpaceLightPos0.xyz) < 1e-4 ? normalize(float3(-2, 5, -4)) : normalize(_WorldSpaceLightPos0.xyz);
                float3 lc = dot(_LightColor0.rgb, 1) > 1e-3 ? _LightColor0.rgb : 1;
                float wrap = saturate((dot(n, l) + _Wrap) / (1 + _Wrap));
                float3 amb = max(ShadeSH9(float4(n, 1)), 0.25);
                float3 v = normalize(_WorldSpaceCameraPos - i.pW);
                float spec = pow(saturate(dot(n, normalize(l + v))), 60) * _Gloss;
                float3 c = t.rgb * (lc * wrap * 0.75 + amb) + spec * lc;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
    FallBack "Legacy Shaders/Transparent/Cutout/VertexLit"
}
