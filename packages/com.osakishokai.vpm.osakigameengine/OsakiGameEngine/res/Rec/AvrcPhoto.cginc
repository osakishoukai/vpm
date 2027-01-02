

#ifndef AVRC_PHOTO_INCLUDED
#define AVRC_PHOTO_INCLUDED
float AvrcShoulder(float v, float gain)
{
    const float knee = 0.925;
    float start = knee / gain;
    if (v <= start) return v * gain;
    float t = saturate((v - start) / (1.0 - start));
    float slope = (gain - knee) / (1.0 - knee);
    return min(0.991, knee + (1.0 - knee) * (slope * t) / (1.0 + (slope - 1.0) * t));
}

float4 AvrcDevelop(float4 raw, float gain)
{
    if (gain <= 1.0 || raw.a < 0.02) return raw;
    float3 rgb = saturate(raw.rgb / raw.a);
    #ifdef UNITY_COLORSPACE_GAMMA
        rgb = GammaToLinearSpace(rgb);
    #endif
    float peak = max(rgb.r, max(rgb.g, rgb.b));
    if (peak <= 0.0) return raw;
    gain = min(gain, 4.0);

    float3 scaled = rgb * (AvrcShoulder(peak, gain) / peak);
    float y = dot(rgb, float3(0.2126, 0.7152, 0.0722));
    float target = AvrcShoulder(y, gain);
    float chroma = min(target / max(y, 0.00001), (0.991 - target) / max(peak - y, 0.00001));
    float saturation = 1.0 - min(rgb.r, min(rgb.g, rgb.b)) / peak;
    rgb = lerp(scaled, target + chroma * (rgb - y), 0.7 * (1.0 - smoothstep(0.55, 0.85, saturation)));
    #ifdef UNITY_COLORSPACE_GAMMA
        rgb = LinearToGammaSpace(rgb);
    #endif
    return float4(max(raw.rgb, rgb * raw.a), raw.a);
}
#endif
// com.osakishokai.vpm.osakigameengine 1.8.15
