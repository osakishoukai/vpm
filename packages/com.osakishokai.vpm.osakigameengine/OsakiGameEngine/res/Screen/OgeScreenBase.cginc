
#include "UnityCG.cginc"
#include "OgeCameraJack.cginc"
#include "../Rec/AvrcPhoto.cginc"
#ifndef OGE_BACK_N
#if defined(OGE_USE_TITLE)
#define OGE_BACK_N 2
#else
#define OGE_BACK_N 0
#endif
#endif
#if defined(OGE_USE_SECRET)
#define OGE_K_SECRET_N 43
#else
#define OGE_K_SECRET_N 0
#endif
#ifdef OGE_TITLE_WORD
#define OGE_CHROME_N 149
#else
#define OGE_CHROME_N 101
#endif
#define OGE_G1 (OGE_G+OGE_BACK_N+OGE_RESULT_N)
#define OGE_TOP_N (OGE_K_SECRET_N+OGE_K_TITLE_N+OGE_CHROME_N)
#define OGE_CREDITS_N 721
#define OGE_PHOTO_AT (OGE_G1+OGE_TOP_N+OGE_CREDITS_N+48+145)
#ifdef OGE_NO_PHOTO
#define OGE_PULL_AT OGE_PHOTO_AT
#else
#define OGE_PULL_AT (OGE_PHOTO_AT+768)
#endif
#ifdef OGE_OS_PASS
#if OGE_OS_PASS == 1
#define STAR_PASS OGE_G
#define OGE_SEG_OUT (id<OGE_G||id>=OGE_G1)
#elif OGE_OS_PASS == 2
#define STAR_PASS OGE_G1
#ifdef OGE_NO_PHOTO
#define OGE_SEG_OUT (id<OGE_G1)
#else
#define OGE_SEG_OUT (id<OGE_G1||id>=OGE_PHOTO_AT)
#endif
#else
#define STAR_PASS OGE_PHOTO_AT
#define OGE_SEG_OUT (id<OGE_PHOTO_AT)
#endif
#if OGE_OS_PASS == 1
#ifndef OGE_SEE_100_108
#define OGE_P_100_108 false
#endif
#ifndef OGE_SEE_90_92
#define OGE_P_90_92 false
#endif
#ifndef OGE_SEE_60
#define OGE_P_60 false
#endif
#ifndef OGE_SEE_100
#define OGE_P_100 false
#endif
#ifndef OGE_SEE_101
#define OGE_P_101 false
#endif
#ifndef OGE_SEE_102
#define OGE_P_102 false
#endif
#ifndef OGE_SEE_103
#define OGE_P_103 false
#endif
#ifndef OGE_SEE_104
#define OGE_P_104 false
#endif
#ifndef OGE_SEE_105
#define OGE_P_105 false
#endif
#ifndef OGE_SEE_90
#define OGE_P_90 false
#endif
#ifndef OGE_SEE_92
#define OGE_P_92 false
#endif
#ifndef OGE_SEE_91
#define OGE_P_91 false
#endif
#ifndef OGE_SEE_13
#define OGE_P_13 false
#endif
#ifndef OGE_SEE_2002
#define OGE_P_2002 false
#endif
#ifndef OGE_SEE_2004
#define OGE_P_2004 false
#endif
#ifndef OGE_SEE_2030
#define OGE_P_2030 false
#endif
#ifndef OGE_SEE_2024
#define OGE_P_2024 false
#endif
#ifndef OGE_SEE_2031
#define OGE_P_2031 false
#endif
#ifndef OGE_SEE_2025
#define OGE_P_2025 false
#endif
#ifndef OGE_SEE_2026
#define OGE_P_2026 false
#endif
#ifndef OGE_SEE_16
#define OGE_P_16 false
#endif
#endif
#if OGE_OS_PASS == 2
#ifndef OGE_SEE_100_108
#define OGE_P_100_108 false
#endif
#ifndef OGE_SEE_100
#define OGE_P_100 false
#endif
#ifndef OGE_SEE_101
#define OGE_P_101 false
#endif
#ifndef OGE_SEE_102
#define OGE_P_102 false
#endif
#ifndef OGE_SEE_103
#define OGE_P_103 false
#endif
#ifndef OGE_SEE_104
#define OGE_P_104 false
#endif
#ifndef OGE_SEE_105
#define OGE_P_105 false
#endif
#ifndef OGE_SEE_110
#define OGE_P_110 false
#endif
#ifndef OGE_SEE_109
#define OGE_P_109 false
#endif
#ifndef OGE_SEE_2002
#define OGE_P_2002 false
#endif
#ifndef OGE_SEE_2004
#define OGE_P_2004 false
#endif
#ifndef OGE_SEE_2020
#define OGE_P_2020 false
#endif
#ifndef OGE_SEE_2030
#define OGE_P_2030 false
#endif
#ifndef OGE_SEE_2003
#define OGE_P_2003 false
#endif
#ifndef OGE_SEE_2001
#define OGE_P_2001 false
#endif
#ifndef OGE_SEE_2023
#define OGE_P_2023 false
#endif
#ifndef OGE_SEE_2024
#define OGE_P_2024 false
#endif
#ifndef OGE_SEE_2031
#define OGE_P_2031 false
#endif
#ifndef OGE_SEE_2007
#define OGE_P_2007 false
#endif
#ifndef OGE_SEE_2021
#define OGE_P_2021 false
#endif
#ifndef OGE_SEE_2022
#define OGE_P_2022 false
#endif
#ifndef OGE_SEE_2036
#define OGE_P_2036 false
#endif
#ifndef OGE_SEE_2026
#define OGE_P_2026 false
#endif
#endif
#if OGE_OS_PASS == 3
#ifndef OGE_SEE_100_108
#define OGE_P_100_108 false
#endif
#ifndef OGE_SEE_90_92
#define OGE_P_90_92 false
#endif
#ifndef OGE_SEE_60
#define OGE_P_60 false
#endif
#ifndef OGE_SEE_100
#define OGE_P_100 false
#endif
#ifndef OGE_SEE_101
#define OGE_P_101 false
#endif
#ifndef OGE_SEE_102
#define OGE_P_102 false
#endif
#ifndef OGE_SEE_103
#define OGE_P_103 false
#endif
#ifndef OGE_SEE_104
#define OGE_P_104 false
#endif
#ifndef OGE_SEE_105
#define OGE_P_105 false
#endif
#ifndef OGE_SEE_90
#define OGE_P_90 false
#endif
#ifndef OGE_SEE_92
#define OGE_P_92 false
#endif
#ifndef OGE_SEE_91
#define OGE_P_91 false
#endif
#ifndef OGE_SEE_109
#define OGE_P_109 false
#endif
#ifndef OGE_SEE_2002
#define OGE_P_2002 false
#endif
#ifndef OGE_SEE_2004
#define OGE_P_2004 false
#endif
#ifndef OGE_SEE_2030
#define OGE_P_2030 false
#endif
#ifndef OGE_SEE_2024
#define OGE_P_2024 false
#endif
#ifndef OGE_SEE_2031
#define OGE_P_2031 false
#endif
#ifndef OGE_SEE_2007
#define OGE_P_2007 false
#endif
#ifndef OGE_SEE_2036
#define OGE_P_2036 false
#endif
#ifndef OGE_SEE_16
#define OGE_P_16 false
#endif
#endif
#endif
#define ROW_OS_EXIT 14
#define ROW_OS_EXIT_END 14
#define ROW_OS_EXIT_ROWS 1
#define ROW_OS_EXIT_FLOATS 4
#define ROW_OS_LOGO 15
#define ROW_OS_LOGO_END 15
#define ROW_OS_LOGO_ROWS 1
#define ROW_OS_LOGO_FLOATS 4
#define ROW_OS_FX 748
#define ROW_OS_FX_END 776
#define ROW_OS_FX_ROWS 29
#define ROW_OS_FX_FLOATS 116
#define ROW_OS_FX_ITEMS 749
#define ROW_OS_FX_WIPE 775
#define ROW_OS_SPARE_FX 777
#define ROW_OS_SPARE_FX_END 784
#define ROW_OS_SPARE_FX_ROWS 8
#define ROW_OS_SPARE_FX_FLOATS 32
#define ROW_OS_CHEER 785
#define ROW_OS_CHEER_END 790
#define ROW_OS_CHEER_ROWS 6
#define ROW_OS_CHEER_FLOATS 24
#define ROW_OS_CHEER_NAME 786
#define ROW_OS_LOADING 791
#define ROW_OS_LOADING_END 791
#define ROW_OS_LOADING_ROWS 1
#define ROW_OS_LOADING_FLOATS 4
#define ROW_OS_SECRET 792
#define ROW_OS_SECRET_END 793
#define ROW_OS_SECRET_ROWS 2
#define ROW_OS_SECRET_FLOATS 8
#define ROW_OS_SECRET_ON 793
#define ROW_OS_RESULT 818
#define ROW_OS_RESULT_END 821
#define ROW_OS_RESULT_ROWS 4
#define ROW_OS_RESULT_FLOATS 16
#define ROW_OS_MENU 822
#define ROW_OS_MENU_END 824
#define ROW_OS_MENU_ROWS 3
#define ROW_OS_MENU_FLOATS 12
#define ROW_OS_MENU_DEVICE 823
#define ROW_OS_MENU_CURSOR 824
#define ROW_OS_CREDITS 825
#define ROW_OS_CREDITS_END 939
#define ROW_OS_CREDITS_ROWS 115
#define ROW_OS_CREDITS_FLOATS 460
#define ROW_OS_CREDITS_GLYPHS 837
#define ROW_OS_CREDITS_INFO 938
#define ROW_OS_CREDITS_HEAD 939
#define ROW_OS_PHOTO 940
#define ROW_OS_PHOTO_END 1021
#define ROW_OS_PHOTO_ROWS 82
#define ROW_OS_PHOTO_FLOATS 328
#define ROW_OS_PHOTO_CARD 941
#define ROW_OS_PHOTO_NUMS 943
#define ROW_OS_PHOTO_NAME 945
#define ROW_OS_PHOTO_LIST 952
#define ROW_OS_SPARE 1022
#define ROW_OS_SPARE_END 1023
#define ROW_OS_SPARE_ROWS 2
#define ROW_OS_SPARE_FLOATS 8
#define AT_OS_FX_ITEMS 1
#define AT_OS_FX_WIPE 27
#define AT_OS_CHEER_NAME 1
#define AT_OS_SECRET_ON 1
#define AT_OS_MENU_DEVICE 1
#define AT_OS_MENU_CURSOR 2
#define AT_OS_CREDITS_GLYPHS 12
#define AT_OS_CREDITS_INFO 113
#define AT_OS_CREDITS_HEAD 114
#define AT_OS_PHOTO_CARD 1
#define AT_OS_PHOTO_NUMS 3
#define AT_OS_PHOTO_NAME 5
#define AT_OS_PHOTO_LIST 12
#define OGE_RESULT_NEW (frac(floor(state(ROW_OS_RESULT+1).w/1.+.02)/2.)>.25)
#define OGE_RESULT_VALUE (int(floor(frac(floor(state(ROW_OS_RESULT+1).w/2.+.02)/8.)*8.+.5)))
#define OGE_RESULT_ASSIST (frac(floor(state(ROW_OS_RESULT+1).w/16.+.02)/2.)>.25)
#define OGE_RESULT_CHEER (frac(floor(state(ROW_OS_RESULT+1).w/32.+.02)/2.)>.25)
#define ORS_ROW ROW_OS_RESULT
float _OgePull;
#define OGE_U 1
#define OGE_FRAG 1
#define OGE_OS_COMPOSE 1
sampler2D_float _PhotoMeter;
#define sampleAt(s,u) tex2Dlod(s,float4((u).x,1.0-(u).y,0.,0.))
float atan2G(float y,float x){return atan2(y,abs(x)+abs(y)<1e-30?1.:x);}
#if defined(SHADER_API_GLES3)
float _OgeNil;
#define OGE_NIL _OgeNil
#else
#define OGE_NIL 0.
#endif
#if defined(SHADER_API_D3D11) || defined(OGE_D3D)
#define OGE_STAY(v) if((v)>1e9)discard
#define OGE_STAYED(c) (c)
#else
static float ogeStay=0.;
#define OGE_STAY(v) ogeStay=(v)
#define OGE_STAYED(c) ((c)+(ogeStay>1e9?1.:0.))
#endif
float ogeDen(float b){return abs(b)<1e-6?1e-6:b;}
float2 ogeDen(float2 b){return float2(ogeDen(b.x),ogeDen(b.y));}
float3 ogeDen(float3 b){return float3(ogeDen(b.x),ogeDen(b.y),ogeDen(b.z));}
float4 ogeDen(float4 b){return float4(ogeDen(b.x),ogeDen(b.y),ogeDen(b.z),ogeDen(b.w));}
int ogeDen(int b){return b==0?1:b;}
uint ogeDen(uint b){return b==0u?1u:b;}
int ogeDivI(int a,int b){return b==0?0:a/(b==0?1:b);}
int ogeModI(int a,int b){return b==0?0:a%(b==0?1:b);}
float ogePull(){return _OgePull;}
float4 state(int i){return tex2Dlod(_Data,float4((i+.5)/OGE_WIDTH,.5,0.,0.));}
static float4 ogeStep;
static float4 ogeStepAt;
static float2 ogeDots;
float2 ogePixel(float2 k){return (abs(ogeStep.xy)+abs(ogeStep.zw))*abs(k);}
float2 ogePixelAt(float2 k){return (abs(ogeStepAt.xy)+abs(ogeStepAt.zw))*abs(k);}
float4 ogePixelStep(){return ogeStep;}
float ogeEdge(float x){return clamp(x+.5,0.,1.);}
float ogeEdgeAt(float d,float wide,float soft){
    wide=max(wide,.000001);
    if(soft<=wide)return ogeEdge(-d/wide);
    float t=clamp(.5-d/max(2.*soft,.000001),0.,1.);return t*t*(3.-2.*t);
}
float ogeCut(float d){return ogeEdgeAt(d,(ogeDots.x+ogeDots.y)*.5,0.);}
static float4 ogeRimNow;
static float4 ogeCastNow;
void ogeBegin(float4 uvStep,float4 atStep,float2 size){OGE_STAY(dot(uvStep,float4(1.,1.,1.,1.))+dot(atStep,float4(1.,1.,1.,1.)));ogeStep=uvStep;ogeStepAt=atStep;ogeDots=ogePixel(size);}
// com.osakishokai.vpm.osakigameengine 1.8.12
