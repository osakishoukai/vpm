// Copyright Osaki Shoukai. MIT. Shared rasterizer for signed-distance font atlases.
#include "UnityCG.cginc"

sampler2D _MainTex;
float4 _MainTex_TexelSize, _ClipRect;
half4 _FaceColor, _OutlineColor, _UnderlayColor;
float _WeightNormal, _WeightBold, _FaceDilate, _OutlineWidth, _OutlineSoftness;
float _GradientScale, _Sharpness, _ScaleRatioA, _ScaleRatioC;
float _UnderlayOffsetX, _UnderlayOffsetY, _UnderlayDilate, _UnderlaySoftness;
float _VertexOffsetX, _VertexOffsetY, _MaskSoftnessX, _MaskSoftnessY;
#ifdef OSAKI_PATTERN
sampler2D _FaceTex, _OutlineTex;
float4 _FaceTex_ST, _OutlineTex_ST;
float _FaceUVSpeedX, _FaceUVSpeedY, _OutlineUVSpeedX, _OutlineUVSpeedY;
#endif

struct Letter
{
    float4 pos : POSITION;
    float2 atlas : TEXCOORD0;
    float2 style : TEXCOORD1;
    half4 tint : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Pixel
{
    float4 screen : SV_POSITION;
    float2 atlas : TEXCOORD0;
    float3 localAndWeight : TEXCOORD1;
    half4 tint : COLOR;
#ifdef OSAKI_PATTERN
    float2 pattern : TEXCOORD2;
#endif
    UNITY_VERTEX_OUTPUT_STEREO
};

Pixel PlaceLetter(Letter v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    Pixel p;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(p);
    v.pos.xy += float2(_VertexOffsetX, _VertexOffsetY);
    p.screen = UnityObjectToClipPos(v.pos);
    p.atlas = v.atlas;
    p.tint = v.tint;
    p.localAndWeight = float3(v.pos.xy, v.style.y < 0 ? _WeightBold : _WeightNormal);
#ifdef OSAKI_PATTERN
    // The second UV channel carries both pattern coordinates as one integer.
    float x = floor(v.style.x / 4096.0);
    p.pattern = float2(x, v.style.x - 4096.0*x) / 511.0;
#endif
    return p;
}

// Positive on the ink side of the contour, in normalized atlas distances.
float Ink(float d, float blur)
{
    return smoothstep(-blur, blur, d);
}

half4 PaintLetter(Pixel p) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(p);
    float sampleD = tex2D(_MainTex, p.atlas).a - 0.5;
    float pixelSize = length(float2(ddx(sampleD), ddy(sampleD)));
    float aa = max(0.0001, 0.95 * pixelSize / max(0.1, 1.0 + _Sharpness));
    float weight = p.localAndWeight.z * 0.125 * _ScaleRatioA;
    float d = sampleD + weight + 0.5 * _ScaleRatioA * _FaceDilate;
    float edge = aa + 0.5 * _ScaleRatioA * _OutlineSoftness;
    half4 face = _FaceColor;
    face.rgb *= p.tint.rgb;
    half4 rim = _OutlineColor;
#ifdef OSAKI_PATTERN
    face *= tex2D(_FaceTex, TRANSFORM_TEX(p.pattern, _FaceTex) + _Time.y * float2(_FaceUVSpeedX, _FaceUVSpeedY));
    rim *= tex2D(_OutlineTex, TRANSFORM_TEX(p.pattern, _OutlineTex) + _Time.y * float2(_OutlineUVSpeedX, _OutlineUVSpeedY));
#endif
    float width = 0;
#if defined(OUTLINE_ON) || defined(OSAKI_PATTERN)
    width = 0.5 * _OutlineWidth * _ScaleRatioA;
#endif
    // The ring is the difference of two filled areas. Keep each layer premultiplied.
    float joinBlur = edge;
#ifdef OSAKI_PATTERN
    // Keep patterned ink crisp where it meets the inside of a substantial border.
    joinBlur = lerp(edge, 0.7 * aa, saturate(width / edge));
#endif
    half outer = Ink(d + width, edge);
    half fill = min(outer, Ink(d - width, joinBlur));
    half border = outer - fill;
    half4 result = half4(face.rgb, 1) * (fill * face.a) + half4(rim.rgb, 1) * (border * rim.a);
#ifdef UNDERLAY_ON
    float2 shift = float2(_UnderlayOffsetX, _UnderlayOffsetY) * _MainTex_TexelSize.xy * (_GradientScale * _ScaleRatioC);
    float shadowD = tex2D(_MainTex, p.atlas - shift).a - 0.5 + weight + 0.5 * _UnderlayDilate * _ScaleRatioC;
    half shadowCoverage = Ink(shadowD, aa + 0.5 * _ScaleRatioC * _UnderlaySoftness);
    result += half4(_UnderlayColor.rgb, 1) * (shadowCoverage * _UnderlayColor.a * saturate(1 - result.a));
#endif
    float2 xy = p.localAndWeight.xy;
    float2 margin = min(xy - _ClipRect.xy, _ClipRect.zw - xy);
    float2 fade = saturate(0.5 + margin / max(0.00001, fwidth(xy) + float2(_MaskSoftnessX, _MaskSoftnessY)));
    return result * (fade.x * fade.y * p.tint.a);
}
