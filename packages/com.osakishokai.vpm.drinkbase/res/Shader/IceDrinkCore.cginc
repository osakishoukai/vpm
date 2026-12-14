

#ifndef ICEDRINK_CORE_INCLUDED
#define ICEDRINK_CORE_INCLUDED

#ifndef LIGHTPROBE_SH
    #define LIGHTPROBE_SH 1
#endif
#include "UnityCG.cginc"
#include "UnityLightingCommon.cginc"

float _Level, _Drink, _Radius, _Bottom;

float4 _ProfA, _ProfB, _ProfC, _ProfD;
float _ProfTop;
float _SurfOff;
float profR(float y)
{
    if (_ProfTop <= _Bottom) return _Radius;
    float t = saturate((y - _Bottom) / (_ProfTop - _Bottom)) * 15;
    float a[16] = { _ProfA.x, _ProfA.y, _ProfA.z, _ProfA.w, _ProfB.x, _ProfB.y, _ProfB.z, _ProfB.w,
                    _ProfC.x, _ProfC.y, _ProfC.z, _ProfC.w, _ProfD.x, _ProfD.y, _ProfD.z, _ProfD.w };
    int i = min((int)t, 14);
    return lerp(a[i], a[i + 1], t - i);
}

float4 _Lobe;
float4 _Foot;

float4 _Spout;
bool inProf(float3 p)
{
    float k = 1;
    if (_Lobe.x > 0) k += _Lobe.x * smoothstep(_Lobe.z, _Lobe.w, p.y) * cos(_Lobe.y * atan2(p.z, p.x));
    if (_Spout.x > 0)
    {
        float sc = max(cos(atan2(p.z, p.x) - _Spout.y), 0);
        float sc2 = sc * sc;
        k += _Spout.x * pow(saturate((p.y - _Spout.z) / max(_Spout.w - _Spout.z, 1e-4)), 1.5) * sc2 * sc2 * sc2;
    }
    return length(p.xz) <= profR(p.y) * k;
}
float4 _Sigma, _SigmaB;
float _Scat, _ScatB, _TwoLayer, _GradLo, _GradHi;

float4 _LSig[4];
float4 _LBnd;
float _LCount;
float _Density;
float4 _BgColor;
float _EnvLight, _SceneLight, _IceEmit, _BotDepth;
float _WallBubbles, _SpaceBubbles, _Rise, _GlassStrength;
float _BaseY, _GlassBody;
sampler2D _GlassNrmTex;
float4 _GlassNrm;
float _IceLook, _IceBubbles, _IceMelt, _Empty, _IceSwirl;
float _IceClear;
float4 _IceSlosh, _UpLocal;

float _IceCubes, _IceCrushed, _IceStack, _IceStatic, _IceFloatMelt;

float _IceLift;
bool iceVisible(float rank, float crushed)
{
    float amt = crushed > 0.5 ? _IceCrushed : _IceCubes;
    float lo = crushed > 0.5 ? min(_IceCubes, 1 - amt) * _IceStack : 0;
    return rank >= lo && rank < lo + amt;
}
sampler2D _IceFaceTex;
sampler2D _ArtTex;
float4 _IceFaceTex_TexelSize;

#define PART_LIQUID 0
#define PART_ICE    1
#define PART_BUBBLE 2
#define PART_GLASS  3

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 uv0 : TEXCOORD0;
    float4 uv1 : TEXCOORD1;
    float4 uv2 : TEXCOORD2;
    float4 uv3 : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f
{
    float4 pos    : SV_POSITION;
    float3 pObj   : TEXCOORD0;
    float3 camObj : TEXCOORD1;
    float3 nrm    : TEXCOORD2;
    float4 uv     : TEXCOORD3;
    float4 grab   : TEXCOORD4;
    float4 col    : TEXCOORD5;
    float3 pW     : TEXCOORD6;
    float4 iceC   : TEXCOORD7;
    float3 iceH   : TEXCOORD8;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

float3 toDisp(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return LinearToGammaSpace(max(c, 0));
#endif
}
float3 toOut(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return GammaToLinearSpace(max(c, 0));
#endif
}

static float3 gUp;
static float  gSurf;
static float  gExitTop, gExitBot, gEnterSide, gDownSin, gMirror, gF, gHit, gSegEnd;
static float4 gW;
static float3 gEntry;

void setupGlass()
{

    gUp = _UpLocal.w > 0.5 ? normalize(_UpLocal.xyz) : normalize(mul((float3x3)unity_WorldToObject, float3(0, 1, 0)));
    gSurf = _Bottom + (_Level - _Bottom) * (1 - _Drink);
}

float surfHeight(float3 p) { return _Empty > 0.5 ? 1e4 : dot(p - float3(0, gSurf, 0), gUp) - _SurfOff; }

float2 liquidSeg(float3 ro, float3 rd)
{
    float tn = 0.0, tf = 1e9, tSide = -1e9;
    gExitTop = 0; gExitBot = 0; gEnterSide = 0;
    gDownSin = -rd.y;

    float a = dot(rd.xz, rd.xz), b = dot(ro.xz, rd.xz), c = dot(ro.xz, ro.xz) - _Radius * _Radius;
    if (a < 1e-8) { if (c > 0) return float2(1, 0); }
    else
    {
        float disc = b * b - a * c;
        if (disc < 0) return float2(1, 0);
        float s = sqrt(disc);
        tSide = (-b - s) / a;
        tn = max(tn, tSide);
        tf = min(tf, (-b + s) / a);
    }
    if (abs(rd.y) > 1e-8)
    {
        float t = (_Bottom - ro.y) / rd.y;
        if (rd.y > 0) tn = max(tn, t);
        else if (t < tf) { tf = t; gExitBot = 1; }
    }
    else if (ro.y < _Bottom) return float2(1, 0);

    if (_Empty > 0.5) return float2(1, 0);
    float rdu = dot(rd, gUp), h = surfHeight(ro);
    if (abs(rdu) > 1e-8)
    {
        float t = -h / rdu;
        if (rdu < 0) tn = max(tn, t);
        else if (t < tf) { tf = t; gExitTop = 1; gExitBot = 0; }
    }
    else if (h > 0) return float2(1, 0);

    gEnterSide = step(abs(tn - tSide), 1e-4);

    if (_ProfTop > _Bottom && tf > tn)
    {

        if (abs(rd.y) > 1e-8)
        {
            float tTop = (_ProfTop - ro.y) / rd.y;
            if (rd.y > 0) tf = min(tf, tTop); else tn = max(tn, tTop);
        }
        else if (ro.y > _ProfTop) return float2(1, 0);
        if (tf <= tn) return float2(1, 0);
        const int N = 20;
        float dt = (tf - tn) / N;
        float t0 = -1, t1 = -1;
        [loop] for (int i = 0; i <= N; i++)
        {
            float3 p = ro + rd * (tn + dt * i);
            if (inProf(p)) { t0 = tn + dt * i; break; }
        }
        if (t0 < 0) return float2(1, 0);
        [loop] for (int j = N; j >= 0; j--)
        {
            float3 p = ro + rd * (tn + dt * j);
            if (inProf(p)) { t1 = tn + dt * j; break; }
        }

        if (t0 > tn + 1e-5)
        {
            float lo = t0 - dt, hi = t0;
            [unroll] for (int k = 0; k < 5; k++) { float m = (lo + hi) * 0.5; float3 p = ro + rd * m; if (inProf(p)) hi = m; else lo = m; }
            t0 = hi; gEnterSide = 1;
        }
        if (t1 < tf - 1e-5)
        {
            float lo = t1, hi = t1 + dt;
            [unroll] for (int k = 0; k < 5; k++) { float m = (lo + hi) * 0.5; float3 p = ro + rd * m; if (inProf(p)) lo = m; else hi = m; }
            t1 = lo; gExitTop = 0; gExitBot = 0;
        }
        tn = t0; tf = t1;
    }
    return float2(tn, tf);
}

float gradG(float y, float lo, float hi)
{
    if (y < lo) return y;
    if (y < hi) { float u = y - lo; return lo + u - u * u / (2 * (hi - lo)); }
    return lo + 0.5 * (hi - lo);
}

float layerH(float3 p) { return dot(p, gUp) / max(gUp.y, 0.15); }
float _Foam, _Art, _SeeMargin, _SurfRefl;

float dot2v(float2 v) { return dot(v, v); }
float sdHeart(float2 p)
{
    p.x = abs(p.x);
    if (p.y + p.x > 1.0) return sqrt(dot2v(p - float2(0.25, 0.75))) - sqrt(2.0) / 4.0;
    return sqrt(min(dot2v(p - float2(0.0, 1.0)), dot2v(p - 0.5 * max(p.x + p.y, 0.0)))) * sign(p.x - p.y);
}

float3 fogc(float3 base, float d, float envL);
float3 surfArt(float3 e)
{

    float rr = max(profR(gSurf), _Radius * 0.5);
    float3 q = e - (float3(0, gSurf, 0) + gUp * _SurfOff);
    float ka = 1.0 / max(1.0 + gUp.y, 0.05);
    float3 t1 = float3(1 - gUp.x * gUp.x * ka, -gUp.x, -gUp.x * gUp.z * ka);
    float3 t2 = float3(-gUp.x * gUp.z * ka, -gUp.z, 1 - gUp.z * gUp.z * ka);
    float2 d = float2(dot(q, t1), dot(q, t2)) / max(rr, 1e-3);
    float dl = length(d);
    if (dl > 0.95)
    {
        float m = fmod(dl - 0.95, 0.5);
        d *= (0.95 - (m < 0.25 ? m : 0.5 - m)) / dl;
    }
    float2 uv = d * 0.485 + 0.5;

    bool tint = _Art > 10.5;
    float idx = floor((tint ? _Art - 10 : _Art) - 0.5);
    float2 cell = float2(fmod(idx, 3), 2 - floor(idx / 3));

    float3 c = toDisp(tex2Dlod(_ArtTex, float4((cell + uv) / 3, 0, 0.5)).rgb);
    if (!tint) return c;
    float lum = dot(c, float3(0.299, 0.587, 0.114));
    float milk = smoothstep(0.66, 0.86, lum);
    float3 body = fogc(float3(0.93, 0.93, 0.92), 4, 1);
    float3 crema = body * (0.82 + 0.45 * saturate((lum - 0.45) / 0.3));
    return lerp(crema, float3(0.97, 0.95, 0.90) * (0.9 + 0.1 * lum), milk);
}

float3 latteArt(float3 e)
{
    float rr = profR(e.y);
    float2 uv = e.xz / max(rr, 1e-3);
    float r = length(uv);
    float2 hp = uv * 1.08 + float2(0, 0.5);
    float heart = 1 - smoothstep(-0.015, 0.03, sdHeart(hp));

    float streak = (1 - smoothstep(0.008, 0.025, abs(uv.x))) * step(-0.68, uv.y) * step(uv.y, 0.3);
    float3 crema = lerp(float3(0.62, 0.42, 0.24), float3(0.42, 0.25, 0.12), smoothstep(0.55, 1.0, r));
    float n = frac(sin(dot(floor(uv * 40), float2(12.9898, 78.233))) * 43758.5453);
    crema *= 0.94 + 0.08 * n;
    float3 milk = float3(0.97, 0.93, 0.86);
    float w = saturate(heart * (1 - streak * 0.55 * step(-0.42, uv.y)) + streak * 0.7 * step(uv.y, -0.42)) * (1 - smoothstep(0.86, 0.96, r));
    return lerp(crema, milk, w);
}

float2 foamCells(float3 p)
{
    float3 c = floor(p), fp = frac(p);
    float d1 = 8, d2 = 8;
    [unroll] for (int z = -1; z <= 1; z++)
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
    {
        float3 g = float3(x, y, z), cc = c + g;
        float3 o = frac(sin(float3(dot(cc, float3(127.1, 311.7, 74.7)), dot(cc, float3(269.5, 183.3, 246.1)), dot(cc, float3(113.5, 271.9, 124.6)))) * 43758.5453);
        float d = length(g + o - fp);
        if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
    }
    return float2(d1, d2);
}
float gradAvg(float ya, float yb)
{
    if (_TwoLayer < 0.5) return 0;
    float lo = _Bottom + _GradLo * (_Level - _Bottom);
    float hi = max(_Bottom + _GradHi * (_Level - _Bottom), lo + 1e-3);
    if (abs(yb - ya) < 1e-4) return saturate((hi - ya) / (hi - lo));
    return (gradG(yb, lo, hi) - gradG(ya, lo, hi)) / (yb - ya);
}

float gradAvgB(float ya, float yb, float bn)
{
    float lo = _Bottom + (bn - 0.03) * (_Level - _Bottom);
    float hi = lo + max(0.06 * (_Level - _Bottom), 1e-3);
    if (abs(yb - ya) < 1e-4) return saturate((hi - ya) / (hi - lo));
    return (gradG(yb, lo, hi) - gradG(ya, lo, hi)) / (yb - ya);
}
float4 layerMix() { return _LSig[0] * gW.x + _LSig[1] * gW.y + _LSig[2] * gW.z + _LSig[3] * gW.w; }

float3 extinct()
{
    if (_LCount > 2.5) { float4 m = layerMix(); return m.rgb * _Density + m.a; }
    return lerp(_Sigma.rgb, _SigmaB.rgb, gF) * _Density + lerp(_Scat, _ScatB, gF);
}

float3 fogc(float3 base, float d, float envL)
{
    float3 st = extinct();
    float3 T = exp(-st * d);
    float3 alb = (_LCount > 2.5 ? layerMix().a : lerp(_Scat, _ScatB, gF)) / max(st, 1e-4);
    return base * T + 0.85 * envL * alb * (1 - T);
}

float juiceBefore(float3 ro, float3 rd, float tp)
{
    gMirror = 0; gF = 0; gHit = 0; gSegEnd = 0; gW = 0;
    float2 s = liquidSeg(ro, rd);
    if (s.y <= s.x || s.x >= tp) return 0;
    gHit = 1; gSegEnd = s.y; gEntry = ro + rd * s.x;
    float tEnd = min(s.y, tp);
    gF = gradAvg(layerH(ro + rd * s.x), layerH(ro + rd * tEnd));
    if (_LCount > 2.5)
    {
        float lya = layerH(ro + rd * s.x), lyb = layerH(ro + rd * tEnd);
        float g1 = gradAvgB(lya, lyb, _LBnd.x), g2 = gradAvgB(lya, lyb, _LBnd.y), g3 = _LCount > 3.5 ? gradAvgB(lya, lyb, _LBnd.z) : 0;
        gW = _LCount > 3.5 ? float4(g1, max(g2 - g1, 0), max(g3 - g2, 0), 1 - g3) : float4(g1, max(g2 - g1, 0), 1 - g2, 0);
    }

    float exitTop = gExitTop, exitBot = gExitBot, enterSide = gEnterSide, downSin = gDownSin;

    if (exitTop > 0.5 && tp > s.y)
    {
        gMirror = 1;
        float3 q = ro + rd * s.y - gUp * 1e-4;
        float2 s2 = liquidSeg(q, reflect(rd, gUp));
        return (s.y - s.x) + max(0, s2.y - s2.x);
    }

    if (exitBot > 0.5 && enterSide > 0.5 && downSin < 0.88 && tp > s.y - 1e-3)
    {
        gMirror = 1;
        float d1 = s.y - s.x;
        float3 n = float3(0, 1, 0);
        float3 hit = ro + rd * s.y + n * 1e-4;
        float2 s2 = liquidSeg(hit, reflect(rd, n));
        float d2 = max(0, s2.y - s2.x);
        return d1 + d2 + (gExitTop > 0.5 ? _BotDepth : 0);
    }
    return max(0, tEnd - s.x);
}

float envScale()
{
    float3 amb = max(ShadeSH9(float4(0, 1, 0, 1)), 0) + _LightColor0.rgb * 0.6;
    float l = dot(toDisp(amb), float3(0.299, 0.587, 0.114));
    return lerp(1, saturate(l * 1.2), _SceneLight);
}
float3 bgColor(float es) { return toDisp(_BgColor.rgb) * es; }

float3 lightDirW()
{
    float3 l = _WorldSpaceLightPos0.xyz;
    if (_WorldSpaceLightPos0.w > 0.5 || dot(l, l) < 1e-4) l = float3(-2, 5, -4);
    return normalize(l);
}

float hash1(float x) { return frac(sin(x * 12.9898 + 4.1414) * 43758.5453); }
float2 hash2(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }

int partOf(appdata v) { return (int)round(v.uv1.x); }

v2f initV2f(appdata v)
{
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.camObj = mul(unity_WorldToObject, float4(_WorldSpaceCameraPos, 1)).xyz;
    return o;
}
void hide(inout v2f o) { o.pos = float4(2, 2, 2, 1); }

UNITY_DECLARE_SCREENSPACE_TEXTURE(_CameraDepthTexture);
float4 _CameraDepthTexture_TexelSize;
float _VRChatMirrorMode;

// 深度の絵が今のカメラの物か(大きさが画面と合う。横は VR の左右並びも)。Editor の Play では、深度を作らないカメラにも
// 別のカメラ(Scene ビュー等)の深度が残り、それで液が全部切られた。合わなければ深度なしの描き方にする
bool hasDepth()
{
    float2 s = _CameraDepthTexture_TexelSize.zw;
    bool mine = abs(s.y - _ScreenParams.y) < 1.5 && (abs(s.x - _ScreenParams.x) < 1.5 || abs(s.x - 2 * _ScreenParams.x) < 1.5);
    return s.x > 16 && mine && _VRChatMirrorMode == 0;
}

v2f vertLiquid(appdata v)
{
    v2f o = initV2f(v);
    if (partOf(v) != PART_LIQUID || _Empty > 0.5) { hide(o); return o; }
#if defined(DRNK_LIQ_NODEPTH)
    if (hasDepth()) { hide(o); return o; }
#elif defined(DRNK_LIQ_DEPTH)
    if (!hasDepth()) { hide(o); return o; }
#endif
    o.pos = UnityObjectToClipPos(v.vertex);
    o.pObj = v.vertex.xyz;
    o.pW = mul(unity_ObjectToWorld, v.vertex).xyz;
#if defined(DRNK_LIQ_ZPUSH)

    o.pos = mul(UNITY_MATRIX_VP, float4(o.pW + normalize(o.pW - _WorldSpaceCameraPos) * 0.006, 1));
#endif
    o.uv = ComputeScreenPos(o.pos);
    return o;
}

void liquidEval(v2f i, bool useDepth, out float3 mulT, out float3 addC)
{
    setupGlass();
    float3 ro = i.camObj, rd = normalize(i.pObj - ro);
    float tp = 1e8;
    if (useDepth)
    {
        float eye = LinearEyeDepth(UNITY_SAMPLE_SCREENSPACE_TEXTURE(_CameraDepthTexture, i.uv.xy / i.uv.w).r);
        float3 rdW = normalize(i.pW - _WorldSpaceCameraPos);
        float3 fwd = -UNITY_MATRIX_V[2].xyz;
        tp = eye / max(dot(rdW, fwd), 1e-4) / length(unity_ObjectToWorld._m00_m10_m20);
    }
    float d = juiceBefore(ro, rd, tp);
    if (gHit < 0.5) discard;
    float es = envScale(), envL = _EnvLight * es;

    bool see = useDepth && _SeeMargin > 0.5 && gMirror < 0.5 && tp < gSegEnd + _SeeMargin;
    if (see) { mulT = exp(-extinct() * d); addC = fogc(0, d, envL); }
    else     { mulT = 0;                   addC = fogc(bgColor(es), d, envL); }

    if (_Foam > 0.5 && _TwoLayer > 0.5)
    {
        float lo = _Bottom + _GradLo * (_Level - _Bottom), hi = _Bottom + _GradHi * (_Level - _Bottom);
        float inFoam = smoothstep(lo, hi, layerH(gEntry));
        if (inFoam > 0.01)
        {

            float top = saturate((layerH(gEntry) - hi) / max(_Level - hi, 1e-3));
            float k = 0.95 + 0.05 * top;
            float3 cream = float3(0.98, 0.96, 0.90) * envL * k;
            addC = lerp(addC, cream, inFoam * 0.97); mulT *= 1 - inFoam;
        }
    }
    if (_Art > 0.5 && abs(surfHeight(gEntry)) < 2e-3 && gMirror < 0.5)
    {
        addC = surfArt(gEntry) * envL; mulT = 0;
    }

    else if (_SurfRefl > 0 && gMirror < 0.5 && abs(surfHeight(gEntry)) < 2e-3)
    {
        float3 upW = normalize(mul((float3x3)unity_ObjectToWorld, gUp));
        float3 vW = normalize(i.pW - _WorldSpaceCameraPos);
        float c = saturate(dot(-vW, upW));

        float F = _SurfRefl * (0.3 + 0.7 * pow(1 - c, 3));
        float3 rW = reflect(vW, upW);
        float3 env = toDisp(DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, rW, 1), unity_SpecCube0_HDR));
        if (dot(env, 1) < 0.03) env = envL * float3(0.92, 0.95, 1.0) * (0.55 + 0.45 * saturate(rW.y * 0.5 + 0.5));

        float3 body = fogc(bgColor(envScale()), 4, envL);
        float3 face = lerp(body, env, 0.25);

        float3 T4 = exp(-extinct() * 4);
        float clear = saturate((T4.r + T4.g + T4.b) / 3);
        float Fr = F * lerp(1, 0.35, clear);
        addC = lerp(addC, face, Fr) + env * F * 0.12 * clear; mulT *= 1 - Fr;
    }
}

float4 fragLiqMul(v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    if (hasDepth()) discard;
    float3 m, a; liquidEval(i, false, m, a);
    return float4(toOut(m), 1);
}
float4 fragLiqAdd(v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    if (hasDepth()) discard;
    float3 m, a; liquidEval(i, false, m, a);
    return float4(toOut(a), 1);
}
float4 fragLiqMulDepth(v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    if (!hasDepth()) discard;
    float3 m, a; liquidEval(i, true, m, a);
    return float4(toOut(m), 1);
}
float4 fragLiqAddDepth(v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    if (!hasDepth()) discard;
    float3 m, a; liquidEval(i, true, m, a);
    return float4(toOut(a), 1);
}

float4 fragLiqZ(v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    setupGlass();
    float3 ro = i.camObj, rd = normalize(i.pObj - ro);
    float2 s = liquidSeg(ro, rd);
    if (s.y <= s.x) discard;
    return 0;
}

float3 qrot(float4 q, float3 v) { float3 t = 2 * cross(q.xyz, v); return v + q.w * t + cross(q.xyz, t); }
float3 qinv(float4 q, float3 v) { return qrot(float4(-q.xyz, q.w), v); }
float4 qmul(float4 a, float4 b) { return float4(a.w * b.xyz + b.w * a.xyz + cross(a.xyz, b.xyz), a.w * b.w - dot(a.xyz, b.xyz)); }

float3 iceMove(float3 p)
{
    float cs = cos(_IceSwirl), sn = sin(_IceSwirl);
    return float3(cs * p.x - sn * p.z, p.y, sn * p.x + cs * p.z) + float3(_IceSlosh.x, _IceSlosh.z, _IceSlosh.y);
}
float4 iceMoveQ(float4 q)
{

    float hs = -_IceSwirl * 0.5;
    return qmul(float4(0, sin(hs), 0, cos(hs)), q);
}

float iceShrink(float3 c, float d0)
{
    float hIce = _IceMelt < -0.5 ? surfHeight(c) : c.y - (_Bottom + (_Level - _Bottom) * (1 - _IceMelt));
    return max(smoothstep(-0.06, d0, -hIce), 1e-3);
}

float3 iceFloat(float3 c, float3 c0)
{
    float3 f = c + gUp * _IceLift;
    if (_IceMelt > -0.5 && _Empty < 0.5 && _IceStatic < 0.5)
    {

        float fm = _IceFloatMelt > -1.5 ? _IceFloatMelt : _IceMelt;

        float hUp = c.y - (_ProfTop > _Bottom ? gSurf : _Bottom + (_Level - _Bottom) * (1 - fm));
        float push = max(surfHeight(c) - hUp, 0);
        f -= gUp * push;
    }
    float rLim = max(_Radius - 0.3, length(c0.xz)), r = length(f.xz);
    if (r > rLim) f.xz *= rLim / r;
    f.y = max(f.y, min(_Bottom + 0.25, c0.y));
    return f;
}

v2f vertIce(appdata v)
{
    v2f o = initV2f(v);
    if (partOf(v) != PART_ICE || !iceVisible(v.uv0.y, v.uv0.w)) { hide(o); return o; }
    setupGlass();

    float3 c0 = v.uv2.xyz;
    float3 c = iceMove(c0);

    float k = _IceStatic > 0.5 ? 1 : iceShrink(c, v.uv2.w);
    float3 cf = iceFloat(c, c0);
    float3 p = cf + (iceMove(v.vertex.xyz) - c) * k;
    o.pos = UnityObjectToClipPos(float4(p, 1));
    o.pObj = p;
    o.pW = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
    o.uv = v.uv0;
    o.col = iceMoveQ(v.uv3);
    o.iceC = float4(cf, k);
    o.iceH = v.uv1.yzw;
    o.nrm = c0;
    return o;
}

float iceCrack(float2 uv, float seed)
{
    float2 g = uv * 2.3 + seed * 7.31;
    float fw = max(length(ddx(g)), length(ddy(g)));
    float2 ip = floor(g), fp = frac(g);
    float f1 = 8, f2 = 8; float2 id = 0;
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
    {
        float2 off = float2(x, y);
        float dd = length(off + hash2(ip + off) - fp);
        if (dd < f1) { f2 = f1; f1 = dd; id = ip + off; }
        else if (dd < f2) f2 = dd;
    }
    float w = 0.035 + fw;
    return saturate(1 - (f2 - f1) / w) * (0.035 / w) * step(0.45, hash1(dot(id, float2(3.1, 7.7)) + seed));
}

float3 iceNormal(float3 lp, float3 h, float bevel)
{
    float3 a = abs(lp / h), s = lp >= 0 ? 1 : -1;
    float3 m = a.x >= a.y && a.x >= a.z ? float3(1, 0, 0) : (a.y >= a.z ? float3(0, 1, 0) : float3(0, 0, 1));
    float3 edge = smoothstep(1 - bevel, 1, a) * (1 - m);
    return normalize((m + edge * 0.9) * s);
}

float boxExit(float3 o, float3 d, float3 h)
{
    float3 dd = abs(d) < 1e-5 ? 1e-5 : d;
    float3 t = ((dd >= 0 ? h : -h) - o) / dd;
    return max(0, min(t.x, min(t.y, t.z)));
}

float ellipsoidChord(float3 o, float3 d, float3 r)
{
    float3 oo = o / r, dd = d / r;
    float a = dot(dd, dd), b = dot(oo, dd), c = dot(oo, oo) - 1;
    float disc = b * b - a * c;
    if (disc <= 0) return 0;
    float s = sqrt(disc);
    return max((-b + s) / a, 0) - max((-b - s) / a, 0);
}

float3 envRefl(float3 rW, float around)
{
    float3 c = toDisp(DecodeHDR(UNITY_SAMPLE_TEXCUBE_LOD(unity_SpecCube0, rW, 1), unity_SpecCube0_HDR));
    float3 sky = around * float3(0.92, 0.95, 1.0) * (0.55 + 0.45 * saturate(rW.y * 0.5 + 0.5));
    return dot(c, 1) < 0.03 ? sky : c;
}

float4 fragIce(v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    setupGlass();
    float4 q = i.col;
    float3 h = i.iceH, c = i.iceC.xyz;
    float k = i.iceC.w;
    float3 ro = i.camObj, dv = i.pObj - ro;
    float tp = length(dv);
    float3 rd = dv / tp;
    float es = envScale(), envL = _EnvLight * es;
    float3 bg = bgColor(es);
    float around = max(envL, bg.x * 0.9);

    float dF = juiceBefore(ro, rd, tp);
    if (gMirror > 0.5) return float4(toOut(fogc(bg, dF, envL)), 1);
    float fF = gF; float4 fW = gW;

    float hS = surfHeight(i.pObj);
    float wAir = smoothstep(-0.04, 0.04, hS);
    bool air = hS > 0;

    float3 lp = clamp(qinv(q, i.pObj - c) / k, -h, h);

    float sd = hash1(dot(round(i.nrm * 64), float3(1.7, 7.3, 13.1))) * 6.28;
    float3 lw = lp / h;
    float3 wav = float3(sin(dot(lw, float3(5.1, 3.7, 2.3)) * 1.3 + sd), sin(dot(lw, float3(-3.1, 4.3, 3.7)) * 1.3 + sd * 1.7), sin(dot(lw, float3(2.3, -2.9, 4.7)) * 1.3 + sd * 2.3));
#ifndef ICEDRINK_ICE_OLD

    float3 nO = qrot(q, normalize(iceNormal(lp, h, 0.25) + wav * 0.08));
#else
    float3 nO = qrot(q, normalize(iceNormal(lp, h, 0.22) + wav * 0.09));
#endif
    float3 nW = normalize(mul((float3x3)unity_ObjectToWorld, nO));
    float3 vW = normalize(_WorldSpaceCameraPos - i.pW);

    float3 rIn = refract(rd, nO, air ? 1.0 / 1.31 : 1.33 / 1.31);
    if (dot(rIn, rIn) < 1e-6) rIn = rd;

    float3 nG = qrot(q, iceNormal(lp, h, 0.0));
    float into = dot(rIn, nG);
    if (into > -0.08) rIn = normalize(rIn - nG * (into + 0.08));
    float3 dl = qinv(q, rIn);
    float tl = boxExit(lp, dl, h);
    float3 pe = i.pObj + rIn * (tl * k);
    float3 nE = qrot(q, iceNormal(lp + dl * tl, h, 0.0));
    float3 rOut = refract(rIn, -nE, surfHeight(pe) > 0 ? 1.31 : 1.31 / 1.33);
    float tir = 0;
    if (dot(rOut, rOut) < 1e-6) { rOut = reflect(rIn, -nE); tir = 1; }

    float dAll = juiceBefore(ro, rd, 1e8);
    float dB = juiceBefore(pe + rOut * 1e-4, rOut, 1e8);
    dB = min(dB, max(dAll - dF - tl * k, 0));
    float3 behind = bg;
    float3 through = fogc(behind, dB, envL);

    float diff = max(dot(nW, lightDirW()), 0);
    float3 side = float3(0.96, 0.97, 1.0) * around * (0.8 + 0.2 * diff);

    float crushed = i.uv.w;
    {

        gF = fF; gW = fW;
        float toOutside = max(0, min(_Radius - length(i.pObj.xz), -hS));
        side *= exp(-extinct() * toOutside * lerp(1.0, 0.1, crushed));
    }
#ifndef ICEDRINK_ICE_OLD

    {
        gF = fF; gW = fW;

        float3 liq = exp(-extinct() * 1.0);
        liq = lerp(liq, 1, wAir * 0.6);
        float3 Ls = lightDirW();
        float dif = 0.55 + 0.45 * max(dot(nW, Ls), 0.0);

        float lit = max(around, 1.0) * 1.12;
        float3 clearIce = lerp(liq, float3(0.94, 0.98, 1.0), 0.3) * lit * (0.75 + 0.25 * dif);
        float3 cloudIce = lerp(liq * 0.75 + float3(0.25, 0.26, 0.28), 1, 0.5) * lit * (0.85 + 0.15 * dif);
        float3 dlc = dl;

        float3 cr = float3(hash1(sd * 1.31 + 0.7), hash1(sd * 2.17 + 1.9), hash1(sd * 3.73 + 2.3));
        float3 cOff = (cr * 2 - 1) * h * 0.22;
        float3 cRad = h * float3(0.68, 0.62, 0.66) * lerp(0.8, 1.05, cr.zxy);
        cRad = min(cRad, h - abs(cOff) - h * 0.06);
        float coreS = ellipsoidChord(lp - cOff, dlc, cRad) / dot(h, 1.0 / 3);
        float coreB = (1.0 - exp(-coreS * 1.15)) * 0.82;

        float whiteAll = abs(_IceLook - 1) < 0.5 ? 1 : 0;
        coreB = lerp(coreB, max(coreB, 0.95), whiteAll);
        float3 body = lerp(clearIce, cloudIce, saturate(coreB));

        if (_IceLook > 1.5)
        {
            float3 a = abs(lp / h);
            float fi = a.x > a.y && a.x > a.z ? 0 : (a.y > a.z ? 1 : 2);
            float2 fuv = fi < 0.5 ? lw.yz : (fi < 1.5 ? lw.xz : lw.xy);
            float fsg = fi < 0.5 ? sign(lw.x) : (fi < 1.5 ? sign(lw.y) : sign(lw.z));
            float rnd = hash1(sd * 3.1 + fi * 7.7 + fsg * 2.3);
            float rot = floor(rnd * 4);
            fuv = rot < 0.5 ? fuv : (rot < 1.5 ? float2(-fuv.y, fuv.x) : (rot < 2.5 ? -fuv : float2(fuv.y, -fuv.x)));
            float cell = floor(frac(rnd * 13.7) * 4);
            float2 tuv = (saturate(fuv * 0.47 + 0.5) + float2(fmod(cell, 2), floor(cell / 2))) * 0.5;

            float px = max(length(ddx(i.pObj)), length(ddy(i.pObj))) / (k * dot(h, 1.0 / 3));
            float lod = log2(max(px * _IceFaceTex_TexelSize.z * 0.25, 1e-4));
            float m = tex2Dlod(_IceFaceTex, float4(tuv, 0, lod)).r;

            float3 whiteS = lerp(liq * 0.25 + 0.75, 1, 0.5) * lit;
            float3 deep = lerp(pow(liq, 1.4), liq, 0.5) * lit;
            float3 painted = lerp(deep, whiteS, smoothstep(0.2, 0.9, m));
            float3 nGW = normalize(mul((float3x3)unity_ObjectToWorld, nG));
            float faceTone = lerp(0.68, 1.12, saturate(0.5 + 0.5 * dot(nGW, normalize(Ls + float3(0, 1.2, 0)))));
            painted *= faceTone;

            float3 aw = abs(lw);
            float second = aw.x + aw.y + aw.z - max(aw.x, max(aw.y, aw.z)) - min(aw.x, min(aw.y, aw.z));
            float rim = smoothstep(0.66, 0.80, second);
            painted = lerp(painted, whiteS * 1.08, rim * 0.8);

            {

                float3 glow = saturate(pow(liq, 0.45) * 1.25);
                float ndvA = saturate(dot(nGW, vW));
                float graze = saturate(1.15 - ndvA + (m - 0.5) * 0.35);

                float deepK = lerp(0.92, 0.62, saturate((1.0 - dot(liq, float3(0.3, 0.5, 0.2))) * 1.5));
                float3 amber = lerp(glow * deepK, glow * 1.12, graze) * lit * lerp(0.85, 1.08, faceTone - 0.68);
                amber = lerp(amber, (glow * 0.5 + 0.55) * lit, saturate(coreB) * 0.3);

                float edge = smoothstep(0.74, 0.86, second);
                float3 rich = glow * glow * lit * 0.95;
                painted = lerp(amber, rich, edge * 0.75);
            }
            body = painted;
        }

        float airIce = _Empty > 0.5 ? 1 : saturate(_IceClear);
        float ndvAir = saturate(dot(normalize(mul((float3x3)unity_ObjectToWorld, nG)), vW));
        float3 awA = abs(lw);
        float edgeA = smoothstep(0.62, 0.9, awA.x + awA.y + awA.z - max(awA.x, max(awA.y, awA.z)) - min(awA.x, min(awA.y, awA.z)));
        float glowA = saturate(pow(1 - ndvAir, 1.5) * 0.9 + edgeA * 0.7);
        float3 seeThru = bg * float3(0.86, 0.93, 1.0) * 0.9 + float3(0.02, 0.03, 0.05) * max(around, 0.5);
        float3 litIce = float3(0.9, 0.95, 1.0) * max(around, 0.6) * (0.85 + 0.15 * dif);
        float3 clearAir = lerp(seeThru, litIce, glowA);
        float3 bodyAir = lerp(clearAir, litIce * 0.95, saturate(coreB * 0.55));

        body = lerp(body, bodyAir, airIce);
        float ndvS = saturate(dot(nW, vW));
        float FS = 0.06 + 0.45 * pow(1.0 - ndvS, 3.0);
        float3 HS = normalize(Ls + vW);
        float nhS = saturate(dot(nW, HS));
        float3 surfS = envRefl(reflect(-vW, nW), around) * FS + max(toDisp(_LightColor0.rgb), around * 0.6) * (pow(nhS, 96) * 0.9 + pow(nhS, 16) * 0.12);
        float3 emitS = lerp(lerp(liq, 1, airIce), float3(0.94, 0.98, 1.0), 0.78) * _IceEmit * (0.7 + 0.3 * saturate(coreB + FS)) * lerp(1, 0.3, airIce);
        gF = fF; gW = fW;

        return float4(toOut(fogc(body + surfS + emitS, dF * 0.7, envL)), 1);
    }
#endif

    float3 cloud = max(side, through * 1.08);

    float core = ellipsoidChord(lp, dl, h * lerp(0.5, 0.7, frac(sd * float3(0.37, 0.61, 0.83)))) / dot(h, 1.0 / 3);

    float coreA = (1 - exp(-core * 0.7)) * lerp(0.9, 0.6, saturate(dot(h, 1.0 / 3) / 0.25));

    coreA = lerp(coreA, max(coreA, 0.95), crushed);

    coreA = max(coreA, 0.55);
    through = lerp(through, cloud, saturate(coreA + tir * 0.3));
    through = lerp(side, through, wAir);

    float ndv = saturate(dot(nW, vW));
    float F0 = lerp(0.004, 0.02, wAir);
    float F = (F0 + (1 - F0) * pow(1 - ndv, 5)) * lerp(0.25, 1.0, wAir);
    float3 L = lightDirW(), H = normalize(L + vW);
    float nh = saturate(dot(nW, H));
    float3 lc = max(toDisp(_LightColor0.rgb), around * 0.6);
    float3 surf = envRefl(reflect(-vW, nW), around) * F + lc * (pow(nh, 160) * 1.6 + pow(nh, 20) * 0.06) * lerp(0.5, 1.0, wAir);
    float3 emit = float3(1.0, 0.97, 0.92) * _IceEmit;
    float3 col = through * (1 - F) + surf + emit;

    gF = fF; gW = fW;
    return float4(toOut(fogc(col, dF, envL)), 1);
}

float4 _UpHist[32];
float4 _UpHistP;
float3 upAt(float lag, float3 upNow)
{
    if (_UpHistP.x < 0.5) return upNow;
    float first = _UpHistP.y * _UpHistP.z;
    float x = lag < first ? lag / max(first, 1e-4) : 1 + (lag - first) / max(_UpHistP.z, 1e-3);
    x = clamp(x, 0, 30.999);
    int i = (int)x;
    return normalize(lerp(_UpHist[i].xyz, _UpHist[i + 1].xyz, x - i) + 1e-6);
}

v2f vertBubble(appdata v)
{
    v2f o = initV2f(v);
    if (partOf(v) != PART_BUBBLE) { hide(o); return o; }
    setupGlass();

    float rank = v.uv1.y, size = v.uv1.z, seed = v.uv1.w;
    float3 p = v.uv2.xyz;
    float kind = v.uv3.x;

    float span = _Level - _Bottom - 0.02;

    float amt = kind < 0.5 ? _WallBubbles : (kind < 1.5 ? _SpaceBubbles : _IceBubbles);
    float fade = 1, pop = 0, onTop = 0;
    if (kind > 0.5 && kind < 1.5)
    {
        if (_Rise > 0)
        {

            float speed = _Rise * (0.6 + 0.8 * hash1(seed * 7.1));
            float tt = p.y + _Time.y * speed / max(span, 0.05);
            float cyc = floor(tt), s = frac(tt);
            float a = hash1(seed * 91.3 + cyc * 1.618) * 6.2831853;

            float rB = profR(_Bottom + 0.01);
            float r = sqrt(hash1(seed * 37.7 + cyc * 2.414)) * (rB - 0.05);
            float3 start = float3(cos(a) * r, _Bottom + 0.01, sin(a) * r);

            float3 upR = normalize(mul((float3x3)unity_WorldToObject, float3(0, 1, 0)));

            float lifeT = max(span, 0.05) / speed;
            float3 upB = upAt(s * lifeT, upR);
            float tiltS = length(upB.xz);
            if (hash1(seed * 13.3 + cyc * 3.7) < saturate(tiltS * 1.6))
            {
                float2 low = -upB.xz / max(tiltS, 1e-4);
                float wa = atan2(low.y, low.x) + (hash1(seed * 5.9 + cyc * 1.3) - 0.5) * 2.6;
                float sy = _Bottom + 0.02 + hash1(seed * 8.7 + cyc * 4.1) * span * 0.9;
                start = float3(cos(wa) * (profR(sy) - 0.02), sy, sin(wa) * (profR(sy) - 0.02));
            }

            float3 rise = 0;
            float hPrev = 0;
            for (int k = 0; k < 6; k++)
            {
                float s1 = s * (k + 1) / 6.0;
                float hk = (0.4 * s1 + 0.6 * s1 * s1) * (span + 0.6);
                rise += upAt((s - s * (k + 0.5) / 6.0) * lifeT, upR) * (hk - hPrev);
                hPrev = hk;
            }
            size *= 0.6 + 0.8 * s;
            p = start + rise;

            float over = surfHeight(p) + size * 0.2;

            if (_Foam > 0.5 && _TwoLayer > 0.5) over = max(over, (layerH(p) - (_Bottom + _GradLo * (_Level - _Bottom))) * max(gUp.y, 0.15) + size * 0.2);
            if (over > 0 && _Empty < 0.5)
            {
                p -= gUp * over;
                onTop = 1;
                pop = saturate((over - 0.15) / 0.06);
                fade = step(over, 0.21);
                size *= 1 + 0.35 * pop;
            }
            if (_ProfTop > _Bottom) p.xz *= max(profR(p.y) - 0.05, 0.01) / max(profR(start.y) - 0.05, 0.01);
            p.xz += float2(sin(_Time.y * 6.0 + seed * 50.0), cos(_Time.y * 5.3 + seed * 40.0)) * 0.006 * (0.3 + s) * (1 - onTop);

            float pr = length(p.xz), rMax = profR(p.y) - 0.02;
            if (pr > rMax) p.xz *= rMax / pr;
            fade *= step(0.02, s);
        }
        else p.y = _Bottom + 0.01 + p.y * span;
    }
    if (kind > 1.5)
    {

        float crB = kind > 2.75 ? 1 : 0;
        float3 ic = iceMove(v.uv3.yzw);
        float k = _IceStatic > 0.5 ? 1 : iceShrink(ic, v.uv2.w);
        if (!iceVisible((kind - 2 - crB) / 0.49, crB)) k = 0;
        p = iceFloat(ic, v.uv3.yzw) + (iceMove(p) - ic) * k;
        size *= k;
        fade = step(0.15, k);
    }

    float vis = step(rank, amt) * fade * max(step(surfHeight(p), 0), onTop);

    if (_Foam > 0.5 && _TwoLayer > 0.5 && kind < 1.5 && layerH(p) > _Bottom + _GradLo * (_Level - _Bottom) + 0.02) vis = 0;
    float3 ro = o.camObj, dv = p - ro;
    float tp = length(dv);
    float d = juiceBefore(ro, dv / tp, tp);
    vis *= 1 - gMirror;
    if (vis < 0.5) { hide(o); return o; }

    float es = envScale(), envL = _EnvLight * es;
    float around = max(envL, bgColor(es).x * 0.9);

    o.col = float4(fogc(lerp(exp(-extinct() * 0.25), 1, 0.8) * around, d * 0.5, envL), pop);

    float scale = length(unity_ObjectToWorld._m00_m10_m20);
    float rad = size * 0.5 * scale;
    float4 mv = mul(UNITY_MATRIX_V, mul(unity_ObjectToWorld, float4(p, 1)));
    mv.xy += v.uv0.xy * rad;

    float4 mvd = mv; mvd.z += rad;
    float4 cp = mul(UNITY_MATRIX_P, mv), cd = mul(UNITY_MATRIX_P, mvd);
    o.pos = float4(cp.xy, cd.z / cd.w * cp.w, cp.w);
    o.uv = v.uv0;
    return o;
}

float4 fragBubble(v2f i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float2 c = i.uv.xy;
    float cs = cos(i.uv.z), sn = sin(i.uv.z);
    float2 e = float2(cs * c.x - sn * c.y, sn * c.x + cs * c.y);
    e.x *= i.uv.w;
    e *= max(1.0, 1.0 / i.uv.w);
    float r = length(e);
    if (r > 1) discard;
    float ring = exp(-pow((r - 0.82) / 0.13, 2));
    float2 hp = c - float2(-0.35, 0.35);
    float hl = exp(-dot(hp, hp) * 40);
    float pop = i.col.a;
    if (pop > 0)
    {

        float sector = floor((atan2(e.y, e.x) / 6.2831853 + 0.5) * 9);
        if (hash1(sector * 7.31 + i.uv.z * 13.7) < pop * 1.2) discard;
        ring *= exp(-pow((r - 0.82) / 0.13, 2) * pop * 2);
        hl = 0;
    }
    float a = saturate(ring * 1.4 + hl * 1.5);
    if (a < 0.35) discard;

    float3 col = i.col.rgb * 1.15 + hl * 0.6;
    return float4(toOut(col), 1);
}

v2f vertGlass(appdata v)
{
    v2f o = initV2f(v);
    if (partOf(v) != PART_GLASS) { hide(o); return o; }
    o.pos = UnityObjectToClipPos(v.vertex);
    o.pObj = v.vertex.xyz;

    o.nrm = UnityObjectToWorldNormal(v.normal);
    o.pW = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.uv = float4(v.uv1.y, 0, 0, 0);
    return o;
}

float band(float x, float c, float w) { return 1 - smoothstep(0, w, abs(x - c)); }

float4 _Dimple, _Dimple2;
bool dimpleNormal(float3 p, out float3 nObj)
{
    nObj = 0;
    float R = length(p.xz);
    if (_Dimple.x <= 0 || R < profR(p.y) + _Dimple2.z) return false;
    float j = round((_Dimple.z - p.y) / _Dimple.y);
    if (j < 0 || j >= _Dimple2.x) return false;
    float yc = _Dimple.z - j * _Dimple.y;
    float stepA = 6.2831853 / _Dimple.x;
    float kf = atan2(p.z, p.x) / stepA - (fmod(j, 2) < 0.5 ? 0.5 : 0);
    float dx = (kf - round(kf)) * stepA * R, dz = p.y - yc;
    float rd = _Dimple.w, q = (dx * dx + dz * dz) / (rd * rd);
    if (q >= 1) return false;
    float g = 3 * _Dimple2.y * sqrt(1 - q) / (rd * rd);
    float3 radial = float3(p.x, 0, p.z) / R, tang = float3(-p.z, 0, p.x) / R;
    nObj = normalize(radial - g * dx * tang - g * dz * float3(0, 1, 0));
    return true;
}

float4 fragGlass(v2f i, float facing : VFACE) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 n = normalize(i.nrm);
    float3 nd;
    bool dimple = dimpleNormal(i.pObj, nd);
    if (dimple) n = normalize(UnityObjectToWorldNormal(nd));

    float nrmDetail = 0;
    if (_GlassNrm.x > 0)
    {
        float u1 = atan2(i.pObj.z, i.pObj.x) / 6.2831853 + 0.5;
        float u2 = frac(u1 + 0.5);
        float gv = i.pObj.y * _GlassNrm.y + _GlassNrm.z;
        float2 guv = float2(u1, gv);

        bool alt = fwidth(u1) > fwidth(u2);
        float2 gdx = alt ? ddx(float2(u2, gv)) : ddx(guv), gdy = alt ? ddy(float2(u2, gv)) : ddy(guv);
        float3 tn = UnpackNormal(tex2Dgrad(_GlassNrmTex, guv, gdx, gdy));
        tn.xy *= _GlassNrm.x;
        float3 upW = normalize(UnityObjectToWorldDir(float3(0, 1, 0)));
        float3 gT = normalize(cross(upW, n) + 1e-5), gB = cross(n, gT);
        n = normalize(n + gT * tn.x + gB * tn.y);
        nrmDetail = saturate(length(tn.xy));
    }

    float footEdge = 0;
    if (_Foot.x > 0 && i.pObj.y < _Foot.w)
    {
        float ph = atan2(i.pObj.z, i.pObj.x);
        float w = _Foot.x * ph;
        float3 tang = normalize(float3(-i.pObj.z, 0, i.pObj.x) + 1e-5);
        float rr = length(i.pObj.xz) / max(_Radius, 0.01);
        float on = smoothstep(_Foot.z, _Foot.z + 0.08, rr) * smoothstep(_Foot.w, _Foot.w - 0.05, i.pObj.y);
        n = normalize(n + UnityObjectToWorldNormal(tang) * sin(w) * _Foot.y * on);
        footEdge = pow(abs(cos(w * 0.5)), 24) * on;
    }
    if (facing < 0) n = -n;
    float3 vW = normalize(_WorldSpaceCameraPos - i.pW);
    float rim = pow(1 - abs(dot(n, vW)), 3);

    float3 R = reflect(-vW, n);
    float az = atan2(R.x, R.z);
    float vert = smoothstep(0.85, 0.4, abs(R.y));
    float s = (band(az, -2.2, 0.07) * 0.9 + band(az, -1.75, 0.025) * 0.5 + band(az, 1.3, 0.04) * 0.65) * vert;
    float k = facing > 0 ? 1.0 : 0.3;
    float envL = _EnvLight * envScale();
    float3 c = (rim * 0.5 + s + nrmDetail * _GlassNrm.w) * k * envL * _GlassStrength;
    if (abs(i.uv.x - 1) < 0.5)
    {

        float rr = length(i.pObj.xz) / max(_Radius, 0.01);
        float edgeRing = smoothstep(0.78, 1.0, rr) * 0.35 + exp(-pow((rr - 0.9) / 0.03, 2)) * 0.25;
        float ndv = abs(dot(n, vW));
        float sheen = 0.05 + 0.25 * pow(1 - ndv, 4);
        c = (sheen + edgeRing) * k * envL * _GlassStrength;
    }

    float alpha = 0;
    c += footEdge * 0.35 * envL * _GlassStrength * k;
    alpha = footEdge * 0.12;
    if (facing > 0)
    {

        if (_BaseY < -1e-4 && i.pObj.y < 0 && abs(n.y) < 0.6)
        {
            float3 rd = normalize(i.pObj - i.camObj);
            float R = length(i.pObj.xz) + 1e-4;
            float A = dot(rd.xz, rd.xz), B = dot(i.pObj.xz, rd.xz), C = dot(i.pObj.xz, i.pObj.xz) - R * R;
            float tx = A > 1e-6 ? max(0, (-B + sqrt(max(B * B - A * C, 0))) / A) : 1e3;
            float ty = rd.y < -1e-5 ? (_BaseY - i.pObj.y) / rd.y : (rd.y > 1e-5 ? -i.pObj.y / rd.y : 1e3);
            float th = min(tx, ty) / max(_Radius, 0.01);
            float body = 1 - exp(-th * 1.6);
            float y01 = saturate(i.pObj.y / _BaseY);
            float topB = exp(-pow(y01 / 0.06, 2));
            float botB = exp(-pow((y01 - 1) / 0.12, 2));

            float dark = exp(-pow((y01 - 0.25) / 0.2, 2)) * 0.45 + exp(-pow((y01 - 0.85) / 0.12, 2)) * 0.3 + 0.25;
            float side = pow(1 - abs(dot(n, vW)), 1.5);
            float inner = exp(-pow((y01 - 0.55) / 0.12, 2)) * 0.35;
            alpha = max(alpha, saturate(body * dark * 0.7 + side * 0.45));
            c += float3(0.36, 0.42, 0.40) * envL * alpha + (topB * 0.6 + botB * 0.8 + inner * body) * envL * _GlassStrength;
        }

        float ra = pow(1 - abs(dot(n, vW)), 2) * _GlassBody * 0.35;
        c += float3(0.12, 0.13, 0.13) * envL * ra;
        alpha = 1 - (1 - alpha) * (1 - ra);

        if (dimple)
        {
            float2 pxz = normalize(i.pObj.xz);
            float sx = dot(nd.xz, float2(-pxz.y, pxz.x)), sy = nd.y;
            float cres = sy * 1.2 + sx * 0.35;
            c += saturate(cres) * envL * _GlassStrength * 0.9;
            float ad = saturate(-cres) * 0.55;
            c += float3(0.08, 0.09, 0.09) * envL * ad;
            alpha = 1 - (1 - alpha) * (1 - ad);
        }
    }
    if (facing < 0)
    {

        setupGlass();
        float3 ro = i.camObj, dv = i.pObj - ro;
        float tp = length(dv);
        float d = juiceBefore(ro, dv / tp, tp);
        c *= gMirror > 0.5 ? 0 : exp(-extinct() * d);
    }
    return float4(toOut(c), alpha);
}

#endif

