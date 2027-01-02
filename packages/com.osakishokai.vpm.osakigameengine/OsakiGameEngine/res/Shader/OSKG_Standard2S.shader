

Shader "Osaki/OsakiGameEngine/Standard2S"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _MainTex ("Albedo (A = cutout)", 2D) = "white" {}
        _Cutoff ("Cutoff", Range(0, 1)) = 0.5
        _Glossiness ("Smoothness", Range(0, 1)) = 0.3
        _Metallic ("Metallic", Range(0, 1)) = 0
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 1
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
        [Enum(Back,2,Off,0)] _Cull ("Culling", Float) = 0
        [HideInInspector] _PaintZone ("0=固定 1=表地 2=枠", Float) = 0
        [HideInInspector] _PaintA ("布・表地", Color) = (0,0,0,0)
        [HideInInspector] _PaintB ("木・フレーム", Color) = (0,0,0,0)
        _Fade ("Fade (持った人の目をふさぐ時。網目に抜く)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        Cull [_Cull]
        CGPROGRAM
        #pragma surface surf Standard addshadow fullforwardshadows
        #pragma target 3.0
        #if defined(SHADER_API_MOBILE)
        #pragma skip_variants INSTANCING_ON
        #endif
        #pragma shader_feature_local _ALPHATEST_ON
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _EMISSION
        sampler2D _MainTex;
        sampler2D _BumpMap;
        sampler2D _EmissionMap;
        fixed4 _Color, _PaintA, _PaintB;
        half _PaintZone;
        half _Glossiness, _Metallic, _Cutoff, _BumpScale, _Fade;
        half4 _EmissionColor;
        struct Input { float2 uv_MainTex; float4 screenPos; fixed facing : VFACE; };
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 tex = tex2D(_MainTex, IN.uv_MainTex);
            fixed4 c = tex * _Color;

            fixed4 paint = _PaintZone < 1.5 ? _PaintA : _PaintB;
            if (_PaintZone > .5 && paint.a > .5)
            {
                half grain = dot(tex.rgb, half3(.2126,.7152,.0722));
                half mean = dot(tex2Dlod(_MainTex, float4(.5,.5,0,12)).rgb, half3(.2126,.7152,.0722));
                half relative = (grain + .035) / (mean + .035);
                c.rgb = saturate(paint.rgb * clamp(relative, .12, 2.0) + saturate(grain - mean - .12) * .6);
            }
            if (_Fade > 0)
            {

                float2 px = floor(IN.screenPos.xy / max(IN.screenPos.w, 1e-5) * _ScreenParams.xy);
                float2 m = fmod(px, 4.0);
                float d = (fmod(m.x + m.y * 2.0, 4.0) * 4.0 + fmod(m.y + m.x * 3.0, 4.0)) / 16.0 + 1.0 / 32.0;
                clip(d - _Fade);
            }
        #if defined(_ALPHATEST_ON)
            clip(c.a - _Cutoff);
        #endif
            o.Albedo = c.rgb;
            o.Alpha = 1;
        #if defined(_NORMALMAP)
            float3 n = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
        #else
            float3 n = float3(0, 0, 1);
        #endif
            n.z *= IN.facing > 0 ? 1 : -1;
            o.Normal = n;
            o.Smoothness = _Glossiness;
            o.Metallic = _Metallic;
        #if defined(_EMISSION)
            o.Emission = tex2D(_EmissionMap, IN.uv_MainTex).rgb * _EmissionColor.rgb;
        #endif
        }
        ENDCG
    }
    FallBack "Diffuse"
}
// com.osakishokai.vpm.osakigameengine 1.8.11
