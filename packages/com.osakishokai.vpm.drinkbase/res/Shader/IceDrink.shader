

Shader "Osaki/VPM/DrinkBase/Drink"
{
    Properties
    {
        [Header(Liquid)]
        _Level ("液面 (注いだ高さ。グラス軸上・氷の配置と対)", Range(0.4, 2.95)) = 2.3
        _Drink ("飲んだ量", Range(0, 1)) = 0
        _Sigma ("吸収 σ RGB (上の層)", Vector) = (0.9, 1.9, 3.6, 0)
        _Scat ("散乱 s (上の層)", Range(0, 1)) = 0
        [Toggle] _TwoLayer ("2層にする", Float) = 0
        _SigmaB ("吸収 σ RGB (下の層)", Vector) = (0.35, 4.5, 2.8, 0)
        _ScatB ("散乱 s (下の層)", Range(0, 1)) = 0.02
        _GradLo ("境目の始まり (底→液面の割合)", Range(0, 1)) = 0.32
        _GradHi ("境目の終わり", Range(0, 1)) = 0.48
        _Density ("濃さ", Range(0.2, 3)) = 1
        _BotDepth ("底の鏡の深さ", Range(0, 2)) = 0.372
        [Header(Light)]
        _BgColor ("背景の平均の明るさ", Color) = (0.93, 0.93, 0.92, 1)
        _EnvLight ("照明の強さ", Range(0, 2)) = 1
        _SceneLight ("ワールドの明るさに合わせる", Range(0, 1)) = 0.5
        _IceEmit ("氷のエミッション", Range(0, 1)) = 0
        [Enum(Core, 0, White, 1, Amber, 2)] _IceLook ("氷の見た目 (Core=白い芯 / White=全体が白 / Amber=琥珀+面の模様)", Float) = 0
        _IceFaceTex ("氷の面の模様 (Amber の時。2x2 のアトラス。白=曇り)", 2D) = "black" {}
        _GlassStrength ("ガラスの映り込み", Range(0, 2)) = 1
        _BaseY ("厚い底の下面の高さ (液の空間。0=厚底なし)", Float) = 0
        _SeeMargin ("液の底より下の内底を見せる距離 (不透明な器。液の空間)", Float) = 0
        _SurfRefl ("液面の映り込み (不透明な器。透き通る液が白い器の中で見えるように。0=なし)", Range(0, 1)) = 0
        _IceClear ("澄んだ液の中の氷を空の時と同じ色で見せる (器が液に合わせて入れる)", Range(0, 1)) = 0
        _Art ("液面の絵の番号 (0=なし 1=ラテアート 2=コーンポタージュ 3=コンソメ 4=カプチーノ 5=エスプレッソ 11=液の色のラテアート)", Float) = 0
        _ArtTex ("液面の絵 (3x3 のアトラス。左上から 1 2 3 / 4 5 6 / 7 8 9)", 2D) = "gray" {}
        [Toggle] _Foam ("上の層は泡 (ビール)", Float) = 0
        _Lobe ("波打つ壁 (振幅, 山の数, 始まりの高さ, 終わりの高さ。液の空間)", Vector) = (0, 0, 0, 0)
        _Spout ("注ぎ口のふくらみ (振幅, 向き rad, 始まりの高さ, 終わりの高さ。液の空間)", Vector) = (0, 0, 0, 0)
        _Dimple ("水玉のくぼみ (周りの数, 段の間隔, 一番上の段の高さ, 玉の半径。液の空間)", Vector) = (0, 0, 0, 0)
        _Dimple2 ("水玉のくぼみ (段の数, 深さ, 外の壁と見なす液からの距離, -)", Vector) = (0, 0, 0, 0)
        _Foot ("足元の型押しの筋 (数, 強さ, 内側の始まり(半径比), この高さより下。液の空間)", Vector) = (0, 0, 0, 0)
        _GlassBody ("ガラスの縁の暗さ (輪郭を出す)", Range(0, 1)) = 0
        [NoScaleOffset] _GlassNrmTex ("器の凹凸のノーマル (PET の胴の模様)", 2D) = "bump" {}
        _GlassNrm ("器の凹凸: 強さ・高さから v への倍率・v のずれ・模様の光り", Vector) = (0, 0, 0, 0)
        [Header(Bubbles)]
        _WallBubbles ("壁の泡", Range(0, 1)) = 0.25
        _SpaceBubbles ("空間の泡", Range(0, 1)) = 0.1
        _IceBubbles ("氷に張り付いた泡", Range(0, 1)) = 0.6
        _Rise ("泡の上昇速度", Range(0, 1)) = 0.24
        [HideInInspector] _Radius ("液体の半径", Float) = 0.93
        [HideInInspector] _Bottom ("底の高さ", Float) = 0.25
        [HideInInspector] _IceSwirl ("氷の回転(ラジアン)", Float) = 0
        [HideInInspector] _IceSlosh ("氷のずれ(グラス空間 xz)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _UpLocal ("水面の上向き(グラス空間。w=1 で使う)", Vector) = (0, 1, 0, 0)
        [HideInInspector] _ProfA ("輪郭の半径 0-3", Vector) = (0,0,0,0)
        [HideInInspector] _ProfB ("輪郭の半径 4-7", Vector) = (0,0,0,0)
        [HideInInspector] _ProfC ("輪郭の半径 8-11", Vector) = (0,0,0,0)
        [HideInInspector] _ProfD ("輪郭の半径 12-15", Vector) = (0,0,0,0)
        [HideInInspector] _ProfTop ("輪郭の上端(<= _Bottom で円柱)", Float) = -100
        [HideInInspector] _SurfOff ("液面のずれ(瓶が傾けた時に量を保つ)", Float) = 0
        [HideInInspector] _Empty ("空(1=液も氷も無し)", Float) = 0
        [HideInInspector] _IceCubes ("角氷の量", Float) = 1
        [HideInInspector] _IceCrushed ("クラッシュアイスの量", Float) = 1
        [HideInInspector] _IceStack ("クラッシュを角氷の上に積む", Float) = 0
        [HideInInspector] _IceStatic ("氷が縮まない・浮かない", Float) = 0
        [HideInInspector] _IceFloatMelt ("氷を浮かせる基準(1-今の量。-2=_IceMelt と同じ)", Float) = -2
        [HideInInspector] _IceMelt ("氷の縮み(1-残りの量。-1=今の液面で)", Float) = -1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-100" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        Pass
        {
            Name "LIQUID_MUL"
            Tags { "LightMode" = "ForwardBase" }
            Cull Front ZWrite Off ZTest LEqual Blend DstColor Zero
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex vertLiquid
            #pragma fragment fragLiqMul
            #pragma target 3.5
            #pragma multi_compile_instancing

            #define DRNK_LIQ_NODEPTH
            #include "IceDrinkCore.cginc"
            ENDCG
        }
        Pass
        {
            Name "LIQUID_ADD"
            Tags { "LightMode" = "ForwardBase" }
            Cull Front ZWrite Off ZTest LEqual Blend One One
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp Equal Pass Zero }
            CGPROGRAM
            #pragma vertex vertLiquid
            #pragma fragment fragLiqAdd
            #pragma target 3.5
            #pragma multi_compile_instancing

            #define DRNK_LIQ_NODEPTH
            #include "IceDrinkCore.cginc"
            ENDCG
        }
        Pass
        {
            Name "LIQUID_MUL_DEPTH"
            Tags { "LightMode" = "ForwardBase" }
            Cull Front ZWrite Off ZTest Always Blend DstColor Zero
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex vertLiquid
            #pragma fragment fragLiqMulDepth
            #pragma target 3.5
            #pragma multi_compile_instancing

            #define DRNK_LIQ_DEPTH
            #include "IceDrinkCore.cginc"
            ENDCG
        }
        Pass
        {
            Name "LIQUID_ADD_DEPTH"
            Tags { "LightMode" = "ForwardBase" }
            Cull Front ZWrite Off ZTest Always Blend One One
            Stencil { Ref 128 ReadMask 128 WriteMask 128 Comp Equal Pass Zero }
            CGPROGRAM
            #pragma vertex vertLiquid
            #pragma fragment fragLiqAddDepth
            #pragma target 3.5
            #pragma multi_compile_instancing

            #define DRNK_LIQ_DEPTH
            #include "IceDrinkCore.cginc"
            ENDCG
        }
        Pass
        {
            Name "ICE"
            Tags { "LightMode" = "ForwardBase" }
            Cull Back ZWrite On ZTest LEqual Blend Off
            CGPROGRAM
            #pragma vertex vertIce
            #pragma fragment fragIce
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "IceDrinkCore.cginc"
            ENDCG
        }
        Pass
        {
            Name "BUBBLE"
            Tags { "LightMode" = "ForwardBase" }
            Cull Off ZWrite On ZTest LEqual AlphaToMask On Blend Off
            CGPROGRAM
            #pragma vertex vertBubble
            #pragma fragment fragBubble
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "IceDrinkCore.cginc"
            ENDCG
        }
        Pass
        {
            Name "GLASS"
            Tags { "LightMode" = "ForwardBase" }
            Cull Off ZWrite Off ZTest LEqual Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vertGlass
            #pragma fragment fragGlass
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "IceDrinkCore.cginc"
            ENDCG
        }
        Pass
        {
            Name "LIQUID_Z"
            Tags { "LightMode" = "ForwardBase" }
            Cull Front ZWrite On ZTest LEqual ColorMask 0
            CGPROGRAM
            #pragma vertex vertLiquid
            #pragma fragment fragLiqZ
            #pragma target 3.5
            #pragma multi_compile_instancing

            #define DRNK_LIQ_ZPUSH

            #include "IceDrinkCore.cginc"
            ENDCG
        }
    }
    FallBack Off
}
