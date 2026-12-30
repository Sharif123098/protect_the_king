// The fog above the forest, used by the sky and by the veil over the treetops, so that both have the same colour in every direction.
// FogWeather sets the haze texture, how far the wind has carried it, how high the fog reaches and what the lamps give it; NightMoods sets moon and lightning.
#ifndef PTK_CEILING
#define PTK_CEILING

TEXTURE2D(_PtkHaze); SAMPLER(sampler_PtkHaze);
float4 _PtkDrift;                       // xy = metres the wind has carried it, z = height of the fog in metres
float4 _PtkGlow, _PtkGlowX, _PtkGlowZ;  // light of the lamps around: from all sides, more from the right (x), more from the north (z)
float4 _PtkMoon;                        // colour, w = size of the disc (0 = behind clouds)
float _PtkBlind;                        // 1 in fog so thick that the sky is no brighter than the wood
float4 _PtkBolt;                        // direction and strength of a lightning flash

float PtkDensity() { return unity_FogParams.x * 0.8326; }

// How thick the fog is towards a direction, about 0 to 1: three layers at different heights that drift at different speeds.
float PtkClouds(float3 d)
{
    float2 way = d.xz / (max(d.y, 0.0) + 0.07), eye = _WorldSpaceCameraPos.xz, wind = _PtkDrift.xy;
    float low = SAMPLE_TEXTURE2D(_PtkHaze, sampler_PtkHaze, (eye + way * 15.0 - wind * 0.8) / 58.0).r;
    float2 bent = (low - 0.5) * 0.11;
    float middle = SAMPLE_TEXTURE2D(_PtkHaze, sampler_PtkHaze, (eye + way * 42.0 - wind * 1.7) / 171.0 + bent).r;
    float high = SAMPLE_TEXTURE2D(_PtkHaze, sampler_PtkHaze, (eye.yx + way.yx * 120.0 - wind.yx * 3.1) / 467.0 - bent * 0.6).r;
    return saturate((low * 0.3 + middle * 0.42 + high * 0.28 - 0.5) * 1.9 + 0.5);
}

// The colour of the closed fog towards a direction. At the horizon it is exactly the fog of the world.
float3 PtkCeiling(float3 d, float clouds)
{
    float up = smoothstep(0.02, 0.42, d.y) * (1.0 - 0.9 * _PtkBlind), dense = PtkDensity();
    float3 colour = unity_FogColor.rgb * (1.0 + up * (clouds * 2.7 - 0.6));
    // Lamps light it faintly from below, on the side where they stand.
    float3 lamps = max(0.0, _PtkGlow.rgb + _PtkGlowX.rgb * d.x + _PtkGlowZ.rgb * d.z);
    colour += lamps * up * (0.25 + 0.95 * clouds) * saturate(0.25 + dense * 45.0) * (1.0 - 0.45 * d.y);
    // The moon shines through the veils: a wide, soft halo.
    float away = length(d - _MainLightPosition.xyz) / (0.030 + 0.012 * _PtkMoon.w);
    colour += _PtkMoon.rgb * (saturate(_PtkMoon.w * 2.0) * up * exp(-dense * 34.0) * (0.13 * exp(-away * 0.4) + 0.045 * exp(-away * 0.11)) * (1.25 - 0.7 * clouds));
    float3 off = d - _PtkBolt.xyz;
    colour += float3(0.30, 0.38, 0.62) * (_PtkBolt.w * up * (0.25 + clouds) * exp(-dot(off, off) * 1.6));
    return colour;
}
#endif
