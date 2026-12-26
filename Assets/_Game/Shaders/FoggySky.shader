// The star sky as a cube map that fades into the scene's fog colour towards the horizon, with a hazy moon.
// NightMoods tints the stars (_PtkSky, w = 1 when set) and the moon (_PtkMoon, w = size of its disc, 0 = hidden by clouds).
Shader "PTK/Foggy Sky"
{
    Properties { _Tex ("Stars", Cube) = "black" {} _Exposure ("Exposure", Float) = 1 _Low ("Fog up to", Float) = 0.3 _High ("Clear from", Float) = 1.05 }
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
            TEXTURECUBE(_Tex); SAMPLER(sampler_Tex);
            CBUFFER_START(UnityPerMaterial)
            float _Exposure, _Low, _High;
            CBUFFER_END
            float4 _PtkSky, _PtkMoon;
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
                half3 sky = SAMPLE_TEXTURECUBE_LOD(_Tex, sampler_Tex, d, 0).rgb * _Exposure;
                sky *= _PtkSky.w > 0.5 ? _PtkSky.rgb : 1;
                half clear = smoothstep(_Low, _High, d.y);
                half3 colour = lerp(unity_FogColor.rgb, sky, clear * 0.9);
                if (_PtkMoon.w > 0.01)
                {
                    // A small disc with darker spots and a wide halo, dimmer the thicker the fog.
                    float away = length(d - _MainLightPosition.xyz) / (0.030 + 0.012 * _PtkMoon.w);
                    float spots = 0.78 + 0.22 * sin(d.x * 160 + 3 * sin(d.y * 120)) * sin(d.z * 140 + 2);
                    float disc = smoothstep(1.0, 0.9, away) * spots;
                    float halo = 0.28 * exp(-away * 0.55) + 0.1 * exp(-away * 0.13);
                    float haze = saturate(1.35 - unity_FogParams.x * 0.8326 * 9.0) * saturate(_PtkMoon.w * 2);
                    colour += _PtkMoon.rgb * ((disc * 0.75 + halo * 0.5) * haze);
                }
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
