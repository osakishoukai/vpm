
Shader "Osaki/OsakiGameEngine/OGE/Thin"
{
    // 端末の画面の板。ゲームの画面を写した絵を、そのままの色で見せる(OgeBoardWindow.ThinOn)。描く順と奥行きは、元の画面と同じ
    Properties { _MainTex ("Game",2D)="black" {} }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+499" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            struct Corner { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Dot { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D _MainTex;
            Dot vert(Corner v)
            {
                Dot o=(Dot)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex.xyz);
                o.uv=v.uv;
                return o;
            }
            float4 frag(Dot i):SV_Target { return float4(tex2D(_MainTex,i.uv).rgb,1.); }
            ENDCG
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.10
