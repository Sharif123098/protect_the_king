// Shared by the passes of Room.shader.
#ifndef PTK_ROOM
#define PTK_ROOM
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Stuff.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float _Strength;
CBUFFER_END
struct Attributes { float4 positionOS : POSITION; float4 uv : TEXCOORD0; float2 at : TEXCOORD3; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 light : TEXCOORD1; float3 at : TEXCOORD3;
#ifdef ROOM_NORMALS
    float3 world : TEXCOORD2;
#endif
};

float3 Place(Attributes input) { return TransformObjectToWorld(input.positionOS.xyz + float3(0, input.uv.z * sin(_Time.y * 1.5 + input.uv.w), 0)); }

Varyings Vert(Attributes input)
{
    Varyings o;
    UNITY_SETUP_INSTANCE_ID(input);
    float3 world = Place(input);
    o.positionCS = TransformWorldToHClip(world);
    o.uv = input.uv.xy;
    o.at = float3(input.at, StuffOf(input.uv.xy));
    #ifdef ROOM_NORMALS
    o.world = world;
    #endif
    float t = _Time.y, own = dot(GetObjectToWorldMatrix()._m03_m23, float2(0.37, 0.71));
    float flicker = 0.10 * sin(t * 7.3 + own) + 0.08 * sin(t * 12.7 + own * 2.0) + 0.07 * sin(t * 3.1 + own);
    half3 light = input.colour.rgb * input.colour.rgb * (4.0 * _Strength) * (1.0 + input.colour.a * flicker);
    o.light = half4(light, ComputeFogFactor(o.positionCS.z));
    return o;
}
#endif
