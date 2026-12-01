

Shader "Osaki/VPM/DrinkBase/GlassTint"
{
    Properties
    {
        _Color ("ガラスの色(掛ける)", Color) = (0.4, 0.65, 0.45, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-101" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Cull Back ZWrite Off Blend DstColor Zero
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float4 _Color;
            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex); return o;
            }
            float4 frag(v2f i) : SV_Target { return float4(_Color.rgb, 1); }
            ENDCG
        }
    }
}
