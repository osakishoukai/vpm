// FlatMeetup_10 / EventCameraSystem / CameraJackShader の UV 投影を手本にする。
// 判定は画面そのもの(板の中心と表の向き)で行う。カメラ印は廃止。
// 画面の板は object 空間で ±.5、幅 .32 m・高さ .18 m(Panel の scale)。表は -Z。
static const float3 ogeJackFront = float3(0., 0., -1.);
// 十分近い = 画面の幅の .6 倍以内。幅 .32 m(標準の大きさ)なら約 19 cm で、旧来の 20 cm と同じ。
// 幅に比例させるので、拡大縮小しても同じ感覚で効く(旧来は距離が一定だった)。
static const float ogeJackNear = .6;
// 表の正面から 60 度以内に居て、画面の方を向いている時だけ。横から覗いた時は効かない。
static const float ogeJackCos = .5;
float _OgeTablet;
float _VRChatCameraMode, _VRChatMirrorMode, _VRChatFaceMirrorMode;

bool ogeJackActive()
{
    // 画角ではデスクトップの目を排除できない。VRChat が手持ちと示す時だけ。
    if (_OgeTablet < .5 || (_VRChatCameraMode != 1 && _VRChatCameraMode != 2) ||
        _VRChatMirrorMode != 0 || _VRChatFaceMirrorMode != 0) return false;
    float3 center = mul(unity_ObjectToWorld, float4(0., 0., 0., 1.)).xyz;
    float width = length(mul(unity_ObjectToWorld, float4(1., 0., 0., 0.)).xyz);
    float3 normal = normalize(mul(unity_ObjectToWorld, float4(ogeJackFront, 0.)).xyz);
    float3 d = _WorldSpaceCameraPos - center;
    float dist = length(d);
    if (dist > width * ogeJackNear) return false;
    float3 forward = -UNITY_MATRIX_V[2].xyz;
    return dot(d / max(dist, 1e-5), normal) >= ogeJackCos && dot(forward, -normal) >= ogeJackCos;
}

// 左上原点。16:9 以外は全景を保ち、余った辺だけ黒にする。
float2 ogeJackFit()
{
    float ratio = (16./9.) * _ScreenParams.y / _ScreenParams.x;
    return min(float2(ratio, 1./ratio), 1.);
}

float4 ogeJackClip(float2 uv)
{
    return float4((uv * 2. - 1.) * float2(1., -_ProjectionParams.x), UNITY_NEAR_CLIP_VALUE, 1.);
}

// カメラ印は廃止。頂点を画面の外へ出し、描かない(ogeJackMark は呼び元の互換のために残す)。
float4 ogeJackMarkPosition(float2 uv, bool jack)
{
    return float4(2.,2.,0.,1.);
}

// 以下は旧来の印の描き方(未使用)。
float4 ogeJackMark(float2 uv)
{
    float2 p = (uv - .5) * float2(54., 36.);
    float2 q = abs(p - float2(0., 2.)) - float2(20., 10.);
    float body = length(max(q, 0.)) - 4.;
    float hood = max(abs(p.x) + max(0., -p.y - 12.) * .6 - 10., abs(p.y + 12.) - 5.);
    clip(-min(body, hood));
    float lens = length(p - float2(0., 2.));
    float ink = smoothstep(8.5, 9.5, lens) + 1. - smoothstep(5., 6., lens);
    return float4(lerp(float3(.012,.02,.032), float3(.38,.48,.59), ink), 1.);
}
// com.osakishokai.vpm.osakigameengine 1.8.13
