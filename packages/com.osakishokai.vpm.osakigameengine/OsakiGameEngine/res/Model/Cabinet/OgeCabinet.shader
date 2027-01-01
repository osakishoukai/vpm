// OGE の標準の筐体(A4)の体。形と光り方だけを持ち、絵と色は作品の宣言から来る。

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
        [HideInInspector] _ScreenColor ("Usual color of the screen (set by the builder). A = the body takes the screen light", Color) = (0,0,0,0)
        _Glow ("Glow", Range(0, 3)) = 1
        _Reflection ("Baked reflection", Range(0, 2)) = 0.7
        _StickXY ("Stick: right, forward", Vector) = (0,0,0,0)
        _Lower ("Lower buttons: Jump, A, B", Vector) = (0,0,0,0)
        _Upper ("Upper buttons: 1, 2, 3", Vector) = (0,0,0,0)
        [Toggle] _Fittings ("Metal and gold line have their own colors (Metal, Thin line)", Float) = 0
        _Ball ("Side art seen through the ball", Range(0, 1)) = 0
        [Header(Hikari cabinet. parts 20 to 25)]
        [NoScaleOffset] _GlowMap ("Baked light: left, right, white, A = shade", 2D) = "black" {}
        [NoScaleOffset] _Brushed ("Brushed metal", 2D) = "white" {}
        _Paint ("Paint", Color) = (.427,.435,.471,1)
        _LightL ("Light, left", Color) = (0,.824,.941,1)
        _LightR ("Light, right", Color) = (1,.078,.722,1)
        _Line ("Light line", Range(0, 2)) = 1
        _Spill ("Light on the body", Range(0, 6)) = 1
        _Down ("Lamp under the title", Range(0, 3)) = 1
        _Room ("Room light on the body", Range(0, 4)) = 2.5
        _Floor ("Own light: the body stays gray in a dark room", Range(0, 2)) = 1
        _Metal ("Metal", Color) = (0.90633,0.91132,0.93092,1)
        _Lamp ("Lamp under the title", Color) = (1.00000,0.97769,0.94528,1)
        [Header(Hikari cabinet 2. parts 0 and 3 and 26 too)]
        [Toggle] _Whole ("Parts 0 and 3 belong to the hikari body", Float) = 0
        _Field ("Lower panel", Color) = (.690,.078,.141,1)
        _FieldLine ("Thin line", Color) = (.910,.718,.314,1)
        [NoScaleOffset] _FieldArt ("Lower panel art, or back art of the standard body. A = art", 2D) = "black" {}
        _FieldUse ("Use the panel art", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" } // 理由: 部屋の明るさ(ライトプローブと主な灯り)を受け取る(3D の体)
            Cull Off ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../Screen/Ozaq.cginc"

            half4 _ScreenColor;half3 _LightColor0;
            sampler2D _Side, _Marquee, _GlowMap, _Brushed, _FieldArt;
            half _Glow, _Reflection, _Line, _Spill, _Down, _Room, _Floor, _Whole, _FieldUse, _Fittings, _Ball;
            half3 _Main, _Dark, _Sub1, _Sub2, _Paint, _LightL, _LightR, _Metal, _Lamp, _Field, _FieldLine;
            float4 _StickXY, _Lower, _Upper;
            struct InputVertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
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
                float4 lamp : TEXCOORD5; // 光る筐体: 焼いた光の UV、左右の色の混ぜ、芯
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
                if(_Whole<.5&&ax>.62&&ax<.785&&v.vertex.z>.54&&v.vertex.y>.070&&v.vertex.y<.68)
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
                o.lamp=float4(v.uv1,v.codes.b,v.codes.a);
                return o;
            }
            half3 room(float3 dir, half mip)
            {
                half4 probe=UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0,dir,mip); // 理由: 部屋の明かりと反射を映す(3D の体)
                return DecodeHDR(probe,unity_SpecCube0_HDR);
            }
            // 光る筐体が自分で持つ明かり。暗い部屋・反射プローブの無い部屋でも、折れ面が向きごとに違う灰色に見える。向きは筐体の座標(前が -z)
            half studio(half3 m)
            {
                half up=.5h+.5h*dot(m,half3(-.10,.72,-.69));return max(.27h,.30h+.80h*up*up+m.x*m.x*(m.y*1.1h-m.z*.8h)); // 後ろの項は、横の折れ面の差を広げる
            }
            // 光る筐体(OgeCabinetHikari.fbx・OgeCabinetHikariB2.fbx)。20 塗装・21 ざらっとした面・22 金属・23 光の隣の濃い面・24 光の線・25 白い灯り。B2 だけ: 0 細い線・3 側面の絵・26 下のパネル
            half3 hikari(FromVertex i, int id)
            {
                const half3 white=_Lamp;
                if (id==25) return white*1.5h;
                if (id==24) // 縁は色そのまま、芯だけ明るい。部屋の明かりは受けない(白けない)
                {
                    half core=i.lamp.w*i.lamp.w*i.lamp.w;
                    return lerp(lerp(_LightL,_LightR,i.lamp.z),half3(1,1,1),.15h*core)*(.6h+1.2h*core)*_Line;
                }
                half3 base=_Paint, own=0;
                half metal=0, gloss=.73h;
                if (id==21) {base*=.52h;gloss=.38h;}
                else if (id==22) {base=lerp(half3(.64,.65,.68)*_Metal/half3(.80,.81,.85),tex2D(_Brushed,i.uv*3).rgb*_Metal,.55h);own=.16h*_Whole*base;metal=1;}
                else if (id==23) {base*=.13h;gloss=.5h;}
                else if (id==0) {base=_FieldLine*.8h;own=.35h*base;metal=.94h;gloss=.8h;}
                else if (id==3) {half3 art=tex2D(_Side,i.uv).rgb;base=.18h*art;own=.80h*art*_Glow;gloss=.42h;}
                else if (id==26) {half4 art=tex2D(_FieldArt,i.uv);base=.9h*lerp(_Field,art.rgb,art.a*_FieldUse);own=.82h*base*_Glow;gloss=.68h;}
                half4 g=tex2D(_GlowMap,i.lamp.xy);
                half3 sq=2*g.rgb*g.rgb; // 焼いた値は明るさの平方根
                half2 halo=sq.rg+.09h*g.rg; // 裾を広げて、となりの面まで色が届くようにする
                half3 lit=(halo.r*_LightL+halo.g*_LightR)*_Line*_Spill+sq.b*white*_Down;
                half3 n=normalize(i.normal);
                half3 v=normalize(UnityWorldSpaceViewDir(i.world));
                half3 m=normalize(mul((float3x3)unity_WorldToObject,n)), mr=mul((float3x3)unity_WorldToObject,reflect(-v,n));
                half edge=pow(1-saturate(abs(dot(n,v))),4);
                half key=studio(m);
                // 部屋の明かりは、色を薄めて(灰色のまま)、明るい部屋では頭打ちにする(白く飛ばさない)
                half3 air=room(n,6)*_Room;
                half much=dot(air,half3(.30,.59,.11));
                air=lerp(much.xxx,air,.35h)*(.55h+.6h*key)/(1+.5h*much);
                half3 wash=air+key*_Floor*half3(.97,.98,1.04);
                half3 f0=lerp(half3(.04,.04,.04),base,metal);
                // 映り込みにも、上に細長い灯りが 1 本ある
                half bar=smoothstep(.10h,.42h,normalize(mr).y)*(1-smoothstep(.62h,.95h,normalize(mr).y));
                half3 mirror=room(reflect(-v,n),(1-gloss)*6)*_Reflection+(.16h+.62h*bar)*_Floor;
                half3 spec=lerp(f0,half3(1,1,1),edge*gloss*.6h)*mirror;
                half shade=lerp(.22h,1,g.a);
                return base*(1-metal)*(wash*shade+lit)+spec*lerp(1,g.a,.7h)+metal*base*lit*.5h+own;
            }
            half facet(float2 p){p=abs(p);return 1-smoothstep(.85,1.05,p.x+p.y+p.x*p.y*5);}
            // 27 床の帯。二重の金の枠の中に菱が並ぶ。UV = 真ん中からの長さ(m)、UV1 = 帯の長さと奥行きの半分(m)。模様の大きさは奥行きに合う
            half3 band(float2 m, float2 h, float2 stepX, float2 stepY)
            {
                float unit=.32/h.y;m*=unit;h*=unit;stepX*=unit;stepY*=unit;
                float2 margin=h-abs(m);float rim=min(margin.x,margin.y),x=abs(m.x);
                float aa=max(.001,margin.x<margin.y?abs(stepX.x)+abs(stepY.x):abs(stepX.y)+abs(stepY.y));
                half ink=1-smoothstep(-aa,aa,min(abs(rim-.035)-.006,abs(rim-.059)-.0025));
                float2 one=float2(frac(x/.30+.5)*.30-.15,m.y);
                half gem=facet(one/.054);
                if(x<.19)gem=facet(m/.16);
                if(x>h.x-.27)gem=facet(float2(x-h.x+.165,m.y)/.093);
                if(x>.185&&x<h.x-.32)ink=max(ink,(1-smoothstep(.002,.006,abs(m.y)))*smoothstep(.052,.072,abs(one.x)));
                return lerp(_Dark+_Main*.1h*(1-.64h*abs(m.y)/h.y),_FieldLine*.62h,max(ink,gem));
            }
            // 部屋の明るさ 0..1。明るい部屋では 1 に近く、暗い部屋では 0 に近い。プローブの無い部屋のため、反射も見て明るい方を採る
            half3 inRoom(half3 n)
            {
                half3 a=max(0,ShadeSH9(half4(n,1))); // 理由: 部屋の明かり(3D の体)
                a+=_LightColor0*(.35h+.65h*saturate(dot(n,_WorldSpaceLightPos0.xyz)))*(1-_WorldSpaceLightPos0.w); // 理由: 部屋の主な灯り(3D の体)
                a=max(a,room(n,6));
                half l=dot(a,half3(.30,.59,.11));
                return 1-exp(-3.2h*lerp(l.xxx,a,.4h));
            }
            // 近い所ほど強く、淡く落ちる 1 つの灯り
            half fall(float3 q,float3 n,half wrap,half size){float d=dot(q,q);return saturate(dot(n,q*rsqrt(d))*(1-wrap)+wrap)*size/(d+size);}
            // 体の中の面へ淡く返る光: 画面(作品の絵から取った決まった色)・看板・縁の線。画面そのものは変えない
            half3 shine(float3 p,float3 n)
            {
                half3 sum=0;
                for(int x=-1;x<=1;x++){
                    float3 q=float3(x*.48,1.315,-.02)-p;float d=dot(q,q);
                    sum+=_ScreenColor.rgb*(saturate(dot(n,q*rsqrt(d))*.85+.15)*saturate(q.z*rsqrt(d))*.1238/(d+.08));
                }
                half3 title=tex2Dlod(_Marquee,float4(.5+p.x*.3,.5,0,6)).rgb;
                title*=.42h/max(.14h,max(title.r,max(title.g,title.b)));        // 暗い看板でも、色のまま一定の明るさ
                sum+=title*fall(float3(clamp(p.x,-.6,.6),1.80,-.30)-p,n,.35h,.10h)*smoothstep(1.80,1.68,p.y);
                sum+=_Sub1*.30h*fall(float3(sign(p.x)*.80,clamp(p.y,.95,1.75),-.22)-p,n,.45h,.012h); // 画面の両脇の縁
                sum+=_Sub1*.30h*fall(float3(clamp(p.x,-.75,.75),.80,-.80)-p,n,.45h,.012h);           // 操作盤の手前の線
                return sum;
            }
            half4 frag(FromVertex i) : SV_Target
            {
                float2 bandX=ddx(i.uv),bandY=ddy(i.uv);
                float3 stepX=ddx(i.model),stepY=ddy(i.model); // 微分はここだけ(どの分岐よりも前。分岐の中だと AMD で細い線が出る)
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); // 理由: 両目で描く(VR)
                int id=(int)round(i.info.x);
                if (id==27) return half4(band(i.uv,i.lamp.xy,bandX,bandY),1);
                if (id>=20||_Whole>.5) return half4(hikari(i,id),1);
                half shade=i.info.y;

                half3 trim=lerp(_Sub1,_FieldLine,_Fittings); // 金の線と飾り
                half3 base=_Dark*.6h;
                half3 emit=0;
                half metal=.22h, gloss=.73h;
                if (id==0) {base=lerp(_Sub1*.8h,_Metal,_Fittings);metal=.94h;gloss=.85h;}           // 金物
                else if (id==2) {base=_Dark*.12h;metal=.05h;gloss=.48h;}     // 影になる板
                else if (id==3 || id==4)                                     // 側面の絵・看板
                {
                    half3 art = id==3 ? tex2D(_Side,i.uv).rgb : tex2D(_Marquee,i.uv).rgb;
                    base=id==3?0:.18h*art; emit=id==3?0:art*1.25h; // 側面の絵は、下で部屋の明るさに合わせる
                    metal=.015h; gloss=.42h;
                }
                else if (id==5) {emit=_Sub1*2.6h;}                           // 灯り
                else if (id==6) {emit=_Sub2*2.4h;}
                else if (id==7) {emit=i.model.y<.095?_Sub2*2.4h:lerp(_Main,_Sub1,.35h)*3.h;}
                else if (id==8) {base=trim*.75h;emit=.17h*base;metal=.85h;gloss=.8h;}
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
                half3 a=lerp(half3(1,1,1),inRoom(n),_ScreenColor.a);
                half3 rgb=base*shade*(1-.63h*metal)*(id==9||id==10?1:lerp(.22h,1,a))+spec+emit*_Glow; // ボタンは暗い部屋でも同じに光る
                if(id==3)rgb+=tex2D(_Side,i.uv).rgb*1.14h*max(a,.25h)*_Glow; // 真っ暗でも絵柄が分かる所まで

                if(id==11){ // 透けた玉: 奥の色を曲げて映し、縁を光らせる
                    float3 viewDir=normalize(mul((float3x3)unity_WorldToObject,v));
                    float3 localN=normalize(mul((float3x3)unity_WorldToObject,n));
                    float3 right=normalize(cross(viewDir,float3(0,1,0))+float3(.0001,0,0)); // float で。half だと .0001 の 2 乗が 0 になり、真上から見た時に割れる
                    half2 lens=half2(dot(localN,right),dot(localN,cross(right,viewDir)));
                    half3 deep=.30h*lerp(_Sub2,_Main,saturate(.5h-lens.y*.6h)), rimColor=lerp(_Sub2,half3(1,1,1),.4h);
                    if(_Ball>0){ // 奥の側面の絵が、玉の中で曲がって見える。縁は主色
                        half3 ray=refract(-v,n,.685h),outRay=refract(ray,-reflect(n,ray),1.46h);
                        float3 to=normalize(mul((float3x3)unity_WorldToObject,outRay));
                        half2 focus=lens-half2(.12,-.60);
                        half3 art=tex2Dlod(_Side,float4(half2(.5,.72)+to.xy*half2(.41,.205),0,1)).rgb;
                        deep=lerp(deep,.88h*art+exp2(-dot(focus,focus)*16)*lerp(_Sub2,half3(1,1,1),.65h)*1.15h,_Ball);
                        rimColor=lerp(rimColor,lerp(_Main,half3(1,1,1),.65h),_Ball);
                    }
                    half under=saturate((-lens.y-.08h)*1.18h),f=1-saturate(dot(n,v));
                    half3 glass=deep+.35h*env+under*under*_Sub2*.6h+smoothstep(.29h,.96h,f)*rimColor*.7h;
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
                    half4 art=tex2D(_FieldArt,float2(.5-xy.x/1.60,xy.y/2.10)); // 背面の絵。幅 1.6m・高さ 2.1m の全体に 1 枚
                    ink=lerp(ink,art.rgb,art.a*_FieldUse);
                    rgb=lerp(rgb*.25+lacquer+ink*.82,trim*.8h,foil)*a;
                }

                float2 side=float2(sign(i.model.x)*(i.model.z-.22),.26-i.model.y);
                float2 uv=.5+side/float2(.2346,.0948);
                if(abs(i.model.x)>.849&&all(abs(uv-.5)<.53)){
                    float2 du=float2(sign(i.model.x)*stepX.z,-stepX.y)/float2(.2346,.0948),dv=float2(sign(i.model.x)*stepY.z,-stepY.y)/float2(.2346,.0948);
                    rgb=lerp(rgb,half3(.032,.007,.133)*lerp(.08h,1,a),ozaqRim(uv,du,dv)); // 縁取り = OZAQ_RIM_INK のリニア値
                    rgb=lerp(rgb,trim*.85h*lerp(.08h,1,a),ozaqInk(uv,du,dv));
                }
                if(_ScreenColor.a>0&&id!=3&&id!=4&&id!=5&&id!=6&&id!=7&&abs(i.model.x)<.86&&i.model.z<0){
                    float3 mn=normalize(mul((float3x3)unity_WorldToObject,n));
                    half3 skin=id==1||id==2?.045h+1.5h*_Dark:.02h+.32h*base;    // 塗りの色を残す(白くかぶせない)
                    half inside=smoothstep(.852,.80,abs(i.model.x)*step(.9,abs(mn.x)*sign(mn.x*i.model.x)));
                    rgb+=skin*shine(i.model,mn)*(inside*lerp(.45h,1,smoothstep(.62,.80,i.model.y))*3.2h);
                    // 画面の縁のにじみは、枠の側だけ
                    float2 rim=max(abs(i.model.xy-float2(0,1.315))-float2(.72,.405),0);float far=length(rim);
                    if(i.model.z>-.20)rgb+=_ScreenColor.rgb*(smoothstep(.002,.012,far)*exp(-far*45)*.10h);
                }
                return half4(rgb,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
// com.osakishokai.vpm.osakigameengine 1.8.3
