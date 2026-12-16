// Copyright Osaki Shoukai. MIT.
Shader "Osaki/VPM/TmpShader/Distance Field"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Distance atlas", 2D) = "white" {}
        [HDR] _FaceColor ("Ink", Color) = (1,1,1,1)
        _FaceDilate ("Ink spread", Range(-1,1)) = 0
        _WeightNormal ("Regular weight", Float) = 0
        _WeightBold ("Bold weight", Float) = 0.75
        _Sharpness ("Edge sharpness", Range(-1,1)) = 0
        [HDR] _OutlineColor ("Border", Color) = (0,0,0,1)
        _OutlineWidth ("Border thickness", Range(0,1)) = 0
        _OutlineSoftness ("Edge blur", Range(0,1)) = 0
        [HDR] _UnderlayColor ("Shadow ink", Color) = (0,0,0,0.5)
        _UnderlayOffsetX ("Shadow X", Range(-1,1)) = 0
        _UnderlayOffsetY ("Shadow Y", Range(-1,1)) = 0
        _UnderlayDilate ("Shadow spread", Range(-1,1)) = 0
        _UnderlaySoftness ("Shadow blur", Range(0,1)) = 0
        _VertexOffsetX ("Position X", Float) = 0
        _VertexOffsetY ("Position Y", Float) = 0

        // Atlas metrics and UI state supplied by the font asset, text renderer or Canvas.
        [HideInInspector] _GradientScale ("SDF radius", Float) = 5
        [HideInInspector] _TextureWidth ("Atlas width", Float) = 512
        [HideInInspector] _TextureHeight ("Atlas height", Float) = 512
        [HideInInspector] _ScaleX ("Scale X", Float) = 1
        [HideInInspector] _ScaleY ("Scale Y", Float) = 1
        [HideInInspector] _ScaleRatioA ("Ink margin", Float) = 1
        [HideInInspector] _ScaleRatioB ("Reserved margin", Float) = 1
        [HideInInspector] _ScaleRatioC ("Shadow margin", Float) = 1
        [HideInInspector] _PerspectiveFilter ("Perspective", Float) = 0.875
        [HideInInspector] _ShaderFlags ("Options", Float) = 0
        [HideInInspector] _ClipRect ("Clip bounds", Vector) = (-32767,-32767,32767,32767)
        [HideInInspector] _MaskSoftnessX ("Clip blur X", Float) = 0
        [HideInInspector] _MaskSoftnessY ("Clip blur Y", Float) = 0
        [HideInInspector] _Stencil ("Reference", Float) = 0
        [HideInInspector] _StencilComp ("Compare", Float) = 8
        [HideInInspector] _StencilOp ("On pass", Float) = 0
        [HideInInspector] _StencilReadMask ("Read bits", Float) = 255
        [HideInInspector] _StencilWriteMask ("Write bits", Float) = 255
        [HideInInspector] _ColorMask ("Channels", Float) = 15
        [Enum(UnityEngine.Rendering.CullMode)] _CullMode ("Culling", Float) = 0

        _FaceTex ("Ink pattern", 2D) = "white" {}
        _OutlineTex ("Border pattern", 2D) = "white" {}
        _FaceUVSpeedX ("Ink scrolling X", Float) = 0
        _FaceUVSpeedY ("Ink scrolling Y", Float) = 0
        _OutlineUVSpeedX ("Border scrolling X", Float) = 0
        _OutlineUVSpeedY ("Border scrolling Y", Float) = 0

        // Retain serialized fields for material interchange. This pass is deliberately unlit.
        [HideInInspector] _Ambient ("Ambient", Float) = 0.5
        [HideInInspector] _Bevel ("Bevel", Float) = 0.5
        [HideInInspector] _BevelClamp ("Clamp", Float) = 0
        [HideInInspector] _BevelOffset ("Origin", Float) = 0
        [HideInInspector] _BevelRoundness ("Curve", Float) = 0
        [HideInInspector] _BevelWidth ("Width", Float) = 0
        [HideInInspector] _BumpFace ("Bump 1", Float) = 0
        [HideInInspector] _BumpMap ("Bump", 2D) = "bump" {}
        [HideInInspector] _BumpOutline ("Bump 2", Float) = 0
        [HideInInspector] _Cube ("Reflection", Cube) = "" {}
        [HideInInspector] _Diffuse ("Diffuse", Float) = 0.5
        [HideInInspector] _EnvMatrixRotation ("Rotation", Vector) = (0,0,0,0)
        [HideInInspector] _GlowColor ("Glow", Color) = (0,1,0,0.5)
        [HideInInspector] _GlowInner ("In", Float) = 0.05
        [HideInInspector] _GlowOffset ("Origin", Float) = 0
        [HideInInspector] _GlowOuter ("Out", Float) = 0.05
        [HideInInspector] _GlowPower ("Power", Float) = 0.75
        [HideInInspector] _LightAngle ("Angle", Float) = 3.1416
        [HideInInspector] _MaskCoord ("Region", Vector) = (0,0,32767,32767)
        [HideInInspector] _ReflectFaceColor ("Reflect 1", Color) = (0,0,0,1)
        [HideInInspector] _ReflectOutlineColor ("Reflect 2", Color) = (0,0,0,1)
        [HideInInspector] _Reflectivity ("Amount", Float) = 10
        [HideInInspector] _SpecularColor ("Specular", Color) = (1,1,1,1)
        [HideInInspector] _SpecularPower ("Power", Float) = 2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Cull [_CullMode]
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            ColorMask [_ColorMask]
            Blend One OneMinusSrcAlpha
            Stencil
            {
                Ref [_Stencil]
                Comp [_StencilComp]
                Pass [_StencilOp]
                ReadMask [_StencilReadMask]
                WriteMask [_StencilWriteMask]
            }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex PlaceLetter
            #pragma fragment PaintLetter
            #pragma shader_feature_local _ UNDERLAY_ON
            #define OSAKI_PATTERN
            #include "OsakiInk.cginc"
            ENDCG
        }
    }
}
