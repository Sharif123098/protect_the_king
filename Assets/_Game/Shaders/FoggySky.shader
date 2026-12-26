// The star sky as a cube map that fades into the scene's fog colour towards the horizon.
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
                half clear = smoothstep(_Low, _High, d.y);
                return half4(lerp(unity_FogColor.rgb, sky, clear * 0.9), 1);
            }
            ENDHLSL
        }
    }
}
