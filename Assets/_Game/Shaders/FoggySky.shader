// The night sky behind drifting fog: a star sky as a cube map, a hazy moon, and above them the ceiling of fog (Ceiling.hlsl), as thick as the fog of the place.
// It covers the sky the way the fog of the world covers what is far, so towards the horizon both become one.
// NightMoods tints the stars (_PtkSky, w = 1 when set) and the moon (_PtkMoon, w = size of its disc, 0 = hidden by clouds).
Shader "PTK/Foggy Sky"
{
    Properties { _Tex ("Stars", Cube) = "black" {} _Exposure ("Exposure", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Ceiling.hlsl"
            TEXTURECUBE(_Tex); SAMPLER(sampler_Tex);
            CBUFFER_START(UnityPerMaterial)
            float _Exposure;
            CBUFFER_END
            float4 _PtkSky;
            struct Varyings { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.position = TransformObjectToHClip(vertex.xyz);
                o.direction = vertex.xyz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float clouds = PtkClouds(d);
                float3 colour = PtkCeiling(d, clouds);
                float thick = PtkDensity() * _PtkDrift.z * (0.2 + 1.5 * clouds) / max(d.y, 0.02), open = exp(-thick * thick);
                if (open > 0.004)
                {
                    float3 sky = SAMPLE_TEXTURECUBE_LOD(_Tex, sampler_Tex, d, 0).rgb * _Exposure * 0.55 * (_PtkSky.w > 0.5 ? _PtkSky.rgb : 1) + unity_FogColor.rgb * 0.45;
                    if (_PtkMoon.w > 0.01)
                    {
                        // A small disc with darker spots.
                        float away = length(d - _MainLightPosition.xyz) / (0.030 + 0.012 * _PtkMoon.w);
                        float spots = 0.78 + 0.22 * sin(d.x * 160 + 3 * sin(d.y * 120)) * sin(d.z * 140 + 2);
                        sky += _PtkMoon.rgb * (smoothstep(1.0, 0.9, away) * spots * 0.75 * saturate(_PtkMoon.w * 2) + 0.12 * exp(-away * 0.55));
                    }
                    colour = lerp(colour, sky, open);
                }
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
