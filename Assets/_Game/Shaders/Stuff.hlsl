// What things are made of, seen from close by: threads, pores, rings and scratches out of the stack of tiles that Grain.cs paints.
// Which stuff it is stands in the x of the palette coordinate, within its colour's column (see Shape.Coat); a mesh that does not say is plain.
#ifndef PTK_STUFF
#define PTK_STUFF

TEXTURE2D_ARRAY(_GrainMap); SAMPLER(sampler_GrainMap);

// normalize() makes no number out of a direction of no length, and the glow spreads one such dot over half the screen. So everything here uses this.
float3 Direction(float3 way) { float size = dot(way, way); return size > 1e-8 ? way * rsqrt(size) : float3(0, 1, 0); }

struct Grained { half3 lean; half light; half shine; };

// tiles a metre, lean, contrast, tile of the second look
static const float4 StuffFine[15] = {
    float4(13, 0.3, 0.8, 16), float4(11, 0.75, 1.0, 15), float4(8, 0.9, 1.1, 15), float4(9, 0.8, 1.0, 15), float4(8.5, 1.0, 1.0, 16), float4(3.5, 0.4, 0.7, 16), float4(9, 1.0, 1.15, 17),
    float4(1, 0, 0, 7), float4(5, 1.0, 1.1, 15), float4(2.2, 0.6, 1.0, 18), float4(9, 1.0, 1.1, 15), float4(1.7, 1.1, 1.15, 18), float4(1.5, 0.9, 1.0, 18), float4(5, 0.6, 1.0, 15), float4(6, 0.8, 1.0, 17) };
// tiles a metre of the second look, its lean, its contrast, shine
static const float4 StuffBroad[15] = {
    float4(3.1, 0.06, 0.45, 0.10), float4(2.1, 0.5, 0.9, 0.0), float4(1.7, 0.55, 1.0, 0.0), float4(2.6, 0.3, 0.9, 0.16), float4(1.6, 0.35, 1.0, 0.55), float4(1.9, 0.22, 0.8, 0.75), float4(2.5, 0.2, 0.7, 0.16),
    float4(1, 0, 0, 0), float4(1.5, 0.4, 0.9, 0.02), float4(0.55, 0.45, 1.0, 0.03), float4(1.5, 0.3, 0.9, 0.0), float4(0.5, 0.5, 1.0, 0.0), float4(0.45, 0.6, 1.0, 0.02), float4(2.0, 0.5, 0.6, 0.32), float4(2.2, 0.5, 1.0, 0.2) };

float StuffOf(float2 uv) { return floor(clamp((frac(uv.x * 16.0) - 0.2) / 0.6, 0.0, 1.0) * 14.0 + 0.5); }

Grained Weave(float2 at, float stuff)
{
    int s = (int)(stuff + 0.5);
    float4 fine = StuffFine[s], broad = StuffBroad[s];
    half4 a = SAMPLE_TEXTURE2D_ARRAY(_GrainMap, sampler_GrainMap, at * fine.x, s);
    // The second look is turned a little, so that the two never repeat together.
    half4 b = SAMPLE_TEXTURE2D_ARRAY(_GrainMap, sampler_GrainMap, float2(at.x * 0.96 + at.y * 0.28, at.y * 0.96 - at.x * 0.28) * broad.x, (int)(fine.w + 0.5));
    Grained g;
    g.lean = half3((a.rg * 2 - 1) * fine.y + (b.rg * 2 - 1) * broad.y, 0);
    g.light = max(0.0, (1 + (a.b * 2 - 1) * fine.z) * (1 + (b.b * 2 - 1) * broad.z));
    g.shine = broad.w * a.a * b.a * 4;
    return g;
}

// Leans a normal the way the surface does. The directions of the tile follow from how it lies on the screen, so no mesh needs tangents.
half3 Leaned(float3 normal, float3 world, float2 at, half2 lean)
{
    float3 dx = ddx(world), dy = ddy(world);
    float2 ax = ddx(at), ay = ddy(at);
    float3 px = cross(dy, normal), py = cross(normal, dx);
    float3 t = px * ax.x + py * ay.x, b = px * ax.y + py * ay.y;
    float most = max(dot(t, t), dot(b, b));
    if (most < 1e-20) return normal;
    return Direction(normal + (t * lean.x + b * lean.y) * rsqrt(most));
}
#endif
