// 時計の針をシェーダーで今の時刻に回す(U# 不要)。ShadowPickup の影(GPU インスタンシング)でも回る。
// 付け方: 針のメッシュの原点を時計の中心に置き、12 時を指した形で作る。針ごとに材質を分け、役(時・分・秒)を選ぶ。
//   針はメッシュの局所の Z 軸の周りに、+Z 側から見て左回り(= -Z 側から見て右回り)に回る。逆なら「逆回り」。
// 時刻は見る人の PC の現地時刻(VRChat の _VRChatTimeEncoded1/2)。OsakiTokeiten の ClockHand から時・分・秒だけを取り出した物。
Shader "Osaki/VPM/ClockHand"
{
    Properties
    {
        _MainTex ("絵", 2D) = "white" {}
        _Color ("色", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = 0.4
        _Metallic ("Metallic", Range(0,1)) = 0
        [HDR] _EmissionColor ("光 (光る針)", Color) = (0,0,0,1)
        [Enum(Hour,0,Minute,1,Second,2)] _Role ("役 (時針/分針/秒針)", Float) = 0
        [Toggle] _Step ("カチッと飛ぶ (分針=毎分 秒針=毎秒)", Float) = 1
        [Toggle] _Reverse ("逆回り", Float) = 0
        _AngleOffset ("角度のずれ (度)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard vertex:vert fullforwardshadows addshadow
        #pragma multi_compile_instancing
        #pragma target 3.5

        uint _VRChatTimeEncoded1;
        uint _VRChatTimeEncoded2;

        sampler2D _MainTex;
        fixed4 _Color;
        half _Glossiness, _Metallic;
        half4 _EmissionColor;
        float _Role, _Step, _Reverse, _AngleOffset;

        struct Input { float2 uv_MainTex; };

        // 1 周のうちの割合(0..1)。e1: bit0-4 UTC 時・5-10 UTC 分・11-16 秒・17-21 現地の時・22-27 現地の分。e2: bit0-9 ミリ秒
        float HandTurn()
        {
            uint e1 = _VRChatTimeEncoded1;
            float h = 10, m = 8, s = 36, ms = 0;   // 時刻が来ない所(エディタ)では 10:08:36
            if (e1 != 0u)
            {
                h = (float)((e1 >> 17) & 0x1Fu);
                m = (float)((e1 >> 22) & 0x3Fu);
                s = (float)((e1 >> 11) & 0x3Fu);
                ms = (float)(_VRChatTimeEncoded2 & 0x3FFu);
            }
            int role = (int)round(_Role);
            bool step = _Step > 0.5;
            float ss = s + (step ? 0 : ms / 1000.0);
            if (role == 0) return (fmod(h, 12.0) + (m + ss / 60.0) / 60.0) / 12.0;
            if (role == 1) return (m + (step ? 0 : ss / 60.0)) / 60.0;
            return ss / 60.0;
        }

        float3 RotZ(float3 p, float a)
        {
            float c = cos(a), s = sin(a);
            return float3(p.x * c + p.y * s, -p.x * s + p.y * c, p.z);
        }

        void vert(inout appdata_full v)
        {
            float a = HandTurn() * 6.28318530718 * (_Reverse > 0.5 ? -1.0 : 1.0) + radians(_AngleOffset);
            v.vertex.xyz = RotZ(v.vertex.xyz, a);
            v.normal = RotZ(v.normal, a);
            v.tangent.xyz = RotZ(v.tangent.xyz, a);
        }

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            o.Albedo = c.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Emission = _EmissionColor.rgb * c.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
