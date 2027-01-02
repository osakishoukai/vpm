Shader "Osaki/OsakiGameEngine/AVRC/Loading"
{
    Properties
    {
        _MainTex ("Game + guide", 2D) = "black" {}
        _Opacity ("Transition", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay+1000" "RenderType"="Overlay" "IgnoreProjector"="True" "ForceNoShadowCasting"="True" "DisableBatching"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Vertex { float4 pos:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varying { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            sampler2D_float _MainTex;
            float _Opacity;
            Varying vert(Vertex v)
            {
                Varying o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(Varying, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float2 p = v.uv * 2 - 1;
                o.pos = float4(p.x, p.y * _ProjectionParams.x, 0.5, 1.0);
                #if defined(USING_STEREO_MATRICES)

                    float2 ray = (p * float2(1,_ProjectionParams.x) + float2(UNITY_MATRIX_P._m02, UNITY_MATRIX_P._m12)) /
                                  float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11);
                    float ipd = distance(unity_StereoWorldSpaceCameraPos[0], unity_StereoWorldSpaceCameraPos[1]);
                    ray.x += (unity_StereoEyeIndex - 0.5) * ipd / 1.45;
                    o.uv = ray / float2(1.58, .88875) + .5;
                #else
                    float aspect = (_ScreenParams.x / _ScreenParams.y) * (9.0 / 16.0);
                    o.uv = p * max(float2(1,1), float2(aspect, 1.0/aspect)) * .5 + .5;
                #endif
                return o;
            }
            fixed4 frag(Varying i):SV_Target
            {
                float2 d = abs(i.uv - .5);
                float border = step(.50001, max(d.x,d.y));
                fixed3 c = tex2D(_MainTex, saturate(i.uv)).rgb;
                return fixed4(lerp(c, float3(.009,.019,.045), border), _Opacity);
            }
            ENDCG
        }
    }
}
// com.osakishokai.vpm.osakigameengine 1.8.14
