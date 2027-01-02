Shader "Osaki/OgeTablet/TabletShell"
{
    Properties { _Flash ("Return", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../../OsakiGameEngine/res/Screen/Ozaq.cginc"

            struct InV {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                half4 tint:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct V {
                float4 pos:SV_POSITION;
                half4 shade:COLOR0;
                float3 n:TEXCOORD0;
                float3 eye:TEXCOORD1;
                float3 model:TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            half _Flash;
            V vert(InV v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(V,o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.n = UnityObjectToWorldNormal(v.normal);
                o.eye = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,v.vertex).xyz);
                o.shade = v.tint;
                o.model = v.vertex.xyz;
                return o;
            }

            half4 frag(V i):SV_Target
            {
                float3 wideX=ddx(i.model),wideY=ddy(i.model); // 微分はここだけ(どの分岐よりも前。分岐の中だと AMD で細い線が出る)
                float2 stepX=wideX.xy,stepY=wideY.xy;
                float3 n = normalize(i.n);
                float3 v = normalize(i.eye);
                half edge = 1 - saturate(dot(n,v));
                half stripe = dot(reflect(-v,n),float3(.73,.659,.18));
                half shine = saturate(1 - abs(stripe-.43)*4.3);
                half metal = saturate(i.shade.a*2);
                half glow = saturate(i.shade.a*2 - 1);
                // 明るい縁(光る線・金・銀。どれも幅 1〜2mm。枠は a が .08 まで)は、1 画素より細くなる遠さでは点々に切れて光るので、枠の色へ溶かす
                half keep = saturate(.0014/max(1e-5,sqrt(max(dot(wideX,wideX),dot(wideY,wideY)))));
                keep *= keep;
                half3 c = lerp(i.shade.rgb,half3(.019,.018,.047),saturate(i.shade.a*2.9-.3)*(1-keep));
                glow *= keep;
                metal *= keep;
                c += (1-glow) * ((.018 + .28*metal) * shine*shine +
                    edge*edge*half3(.12,.15,.23)*(.25+.75*metal));
                c *= 1 + 1.55*glow;

                c *= 1 + .38h * glow * _Flash;

                float2 uv=.5-(i.model.xy+float2(0,.018))/float2(.09384,.03792);
                if(i.model.z>.004&&i.model.z<.0076&&all(abs(uv-.5)<.51))
                    c=lerp(c,half3(.78,.85,1),ozaqInk(uv,-stepX/float2(.09384,.03792),-stepY/float2(.09384,.03792)));
                return half4(c,1);
            }
            ENDCG
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
