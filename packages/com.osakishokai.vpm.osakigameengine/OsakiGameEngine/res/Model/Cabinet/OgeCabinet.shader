// OGE の標準の筐体(A4)の体。形と光り方だけを持ち、絵と色は作品の宣言から来る(port.cjs → OgeUnitBuilder)。
// VRChat にしか無い 3D の体なので手書き。許しは exit_layer.cjs の CABINET の 1 本だけ。ゲームの画面はここに描かない
Shader "Osaki/OsakiGameEngine/OGE/Cabinet"
{
    Properties
    {
        [NoScaleOffset] _Side ("Side art", 2D) = "black" {}
        [NoScaleOffset] _Marquee ("Marquee art", 2D) = "black" {}
        _Main ("Main color", Color) = (.302,.263,.510,1)
        _Dark ("Body color", Color) = (.090,.071,.208,1)
        _Sub1 ("Trim and first button", Color) = (1,.863,.400,1)
        _Sub2 ("Light and second button", Color) = (.494,.965,1,1)
        _Glow ("Glow", Range(0, 3)) = 1
        _Reflection ("Baked reflection", Range(0, 2)) = 0.7
        _StickXY ("Stick: right, forward", Vector) = (0,0,0,0)
        _Lower ("Lower buttons: Jump, A, B", Vector) = (0,0,0,0)
        _Upper ("Upper buttons: 1, 2, 3", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="Always" }
            Cull Off ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../Screen/Ozaq.cginc"

            sampler2D _Side, _Marquee;
            half _Glow, _Reflection;
            half3 _Main, _Dark, _Sub1, _Sub2;
            float4 _StickXY, _Lower, _Upper;
            struct InputVertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float4 codes : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID // 理由: 両目で描く(VR)
            };
            struct FromVertex
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float3 world : TEXCOORD2;
                float2 info : TEXCOORD3;
                float3 model : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO // 理由: 両目で描く(VR)
            };
            float2 turn(float2 v, float a)
            {
                float s, c;
                sincos(a, s, c);
                return float2(c*v.x-s*v.y, s*v.x+c*v.y);
            }
            FromVertex vert(InputVertex v)
            {
                FromVertex o;
                UNITY_SETUP_INSTANCE_ID(v); // 理由: 両目で描く(VR)
                UNITY_INITIALIZE_OUTPUT(FromVertex,o); // 理由: 両目で描く(VR)
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); // 理由: 両目で描く(VR)
                // 前へ出た縁を、脚の所だけ平らにする
                float ax=abs(v.vertex.x);
                if(ax>.62&&ax<.785&&v.vertex.z>.54&&v.vertex.y>.070&&v.vertex.y<.68)
                    v.vertex.z=min(v.vertex.z,.54);
                int groupId = (int)round(255*v.codes.g);
                if (groupId == 1)
                {

                    const float3 pivot = float3(-.270,.812,-.529);
                    float3 p = v.vertex.xyz - pivot;
                    float2 a = clamp(_StickXY.xy,-1,1) * float2(-.26179939,.26179939);
                    p.xy=turn(p.xy,a.x);
                    p.yz=turn(p.yz,a.y);
                    v.normal.xy=turn(v.normal.xy,a.x);
                    v.normal.yz=turn(v.normal.yz,a.y);
                    v.vertex.xyz=p+pivot;
                }
                else if (groupId >= 2 && groupId <= 7)
                {
                    float3 depress = groupId<5 ? _Lower.xyz : _Upper.xyz;
                    float d = (groupId==2 || groupId==5) ? depress.x :
                              (groupId==3 || groupId==6) ? depress.y : depress.z;
                    v.vertex.y -= .004*saturate(d);
                }
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;o.model=v.vertex.xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.info=float2(v.codes.r*255,v.codes.b);
                return o;
            }
            half4 frag(FromVertex i) : SV_Target
            {
                float3 stepX=ddx(i.model),stepY=ddy(i.model); // 微分はここだけ(どの分岐よりも前。分岐の中だと AMD で細い線が出る)
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); // 理由: 両目で描く(VR)
                int id=(int)round(i.info.x);
                half shade=i.info.y;

                half3 base=_Dark*.6h;
                half3 emit=0;
                half metal=.22h, gloss=.73h;
                if (id==0) {base=_Sub1*.8h;metal=.94h;gloss=.85h;}           // 金物
                else if (id==2) {base=_Dark*.12h;metal=.05h;gloss=.48h;}     // 影になる板
                else if (id==3 || id==4)                                     // 側面の絵・看板
                {
                    half3 art = id==3 ? tex2D(_Side,i.uv).rgb : tex2D(_Marquee,i.uv).rgb;
                    base=.18h*art; emit=art*(id==3 ? .96h : 1.25h);
                    metal=.015h; gloss=.42h;
                }
                else if (id==5) {emit=_Sub1*2.6h;}                           // 灯り
                else if (id==6) {emit=_Sub2*2.4h;}
                else if (id==7) {emit=i.model.y<.095?_Sub2*2.4h:lerp(_Main,_Sub1,.35h)*3.h;}
                else if (id==8) {base=_Sub1*.75h;emit=.17h*base;metal=.85h;gloss=.8h;}
                else if (id==9) {base=_Sub1;emit=.6h*base;gloss=.82h;}       // ボタン
                else if (id==10) {base=_Sub2;emit=.6h*base;gloss=.82h;}
                else if (id==11) {base=_Dark*.5h;metal=.02h;gloss=.99h;}     // レバーの玉
                else if (id==12) {base=half3(.09,.09,.10);metal=.85h;gloss=.83h;}
                else if (id==13) return half4(_Dark*.06h,1);
                half3 n=normalize(i.normal);
                half3 v=normalize(UnityWorldSpaceViewDir(i.world));
                half3 r=reflect(-v,n);
                half4 probe=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,r,(1-gloss)*6); // 理由: 部屋の反射を映す(3D の体)
                half3 env=DecodeHDR(probe,unity_SpecCube0_HDR);
                half edge=pow(1-saturate(abs(dot(n,v))),4);
                half3 f0=lerp(half3(.035,.035,.035),base,metal);
                half3 spec=lerp(f0,half3(1,1,1),edge)*env*gloss*_Reflection;
                half3 rgb=base*shade*(1-.63h*metal)+spec+emit*_Glow;

                if(id==11){ // 透けた玉: 奥の色を曲げて映し、縁を光らせる
                    float3 viewDir=normalize(mul((float3x3)unity_WorldToObject,v));
                    float3 localN=normalize(mul((float3x3)unity_WorldToObject,n));
                    float3 right=normalize(cross(viewDir,float3(0,1,0))+float3(.0001,0,0)); // float で。half だと .0001 の 2 乗が 0 になり、真上から見た時に割れる
                    half2 lens=half2(dot(localN,right),dot(localN,cross(right,viewDir)));
                    half3 deep=lerp(_Sub2,_Main,saturate(.5h-lens.y*.6h));
                    half under=saturate((-lens.y-.08h)*1.18h),f=1-saturate(dot(n,v));
                    half3 glass=.30h*deep+.35h*env+under*under*_Sub2*.6h+smoothstep(.29h,.96h,f)*lerp(_Sub2,half3(1,1,1),.4h)*.7h;
                    half2 light=lens-half2(-.41,.52),glint=lens-half2(.61,.22);
                    glass+=exp2(-dot(light,light)*39)*1.5h+exp2(-dot(glint,glint)*93)*.7h;
                    return half4(glass,1);
                }

                if(id==1 && i.model.z>.40 && i.model.y>.098 && abs(i.model.x)<.79){
                    float2 xy=i.model.xy;
                    float2 nightUV=float2(.5-xy.x/1.60, .764+(xy.y-1.53)/2.40);
                    half3 ink=tex2D(_Side,nightUV).rgb;
                    float2 panel=abs(xy-float2(0,.666));
                    bool door=i.model.z>.565 && panel.x<.584 && panel.y<.376;
                    float2 margin=door?float2(.556,.344)-panel:float2(.754,.950)-abs(xy-float2(0,1.086));
                    float edgeDist=min(margin.x,margin.y);
                    float aa=max(.0005,margin.x<margin.y?abs(stepX.x)+abs(stepY.x):abs(stepX.y)+abs(stepY.y));
                    half foil=1-smoothstep(.003-aa,.003+aa,abs(edgeDist));
                    half3 lacquer=lerp(_Dark*.45h,_Dark*.95h,saturate(xy.y*.5));

                    ink*=smoothstep(1.06,1.23,xy.y);
                    rgb=lerp(rgb*.25+lacquer+ink*.82,_Sub1*.8h,foil);
                }

                float2 side=float2(sign(i.model.x)*(i.model.z-.22),.26-i.model.y);
                float2 uv=.5+side/float2(.2346,.0948);
                if(abs(i.model.x)>.849&&all(abs(uv-.5)<.51))
                    rgb=lerp(rgb,_Sub1*.85h,ozaqInk(uv,float2(sign(i.model.x)*stepX.z,-stepX.y)/float2(.2346,.0948),float2(sign(i.model.x)*stepY.z,-stepY.y)/float2(.2346,.0948)));
                return half4(rgb,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
