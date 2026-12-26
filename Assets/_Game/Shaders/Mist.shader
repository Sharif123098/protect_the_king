// Soft cards of drifting mist that always face the camera.
// Mesh data: position = card centre, uv = corner 0..1, uv2 = (width, height, seed, opacity).
// The object's matrix carries more: m00 = size, m11 = opacity, m10 = seed, third column = light of the lamps around it (blue + 1).
// This lets MistField fade and colour each instance without extra data. An ordinary, unscaled object gets none of it.
Shader "ProtectTheKing/Mist"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.78, 0.88, 1, 1)
        _Brighten ("Brighter than the fog", Float) = 2
        _Opacity ("Opacity", Range(0, 1)) = 0.5
        _Drift ("Drift speed", Float) = 0.07
        _Far ("Far fade distance", Float) = 160
        _Near ("Gone nearer than", Float) = 3
        _Soft ("Fades before surfaces, per metre", Float) = 0.3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Pass
        {
            Name "Mist"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Brighten;
                float _Opacity;
                float _Drift;
                float _Far;
                float _Near;
                float _Soft;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 card : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;   // xy = corner, zw = noise position
                float3 data : TEXCOORD1; // opacity, eye depth, fog
                half3 light : TEXCOORD2;
            };

            TEXTURE2D(_PtkHaze); SAMPLER(sampler_PtkHaze); // painted by FogWeather

            float PtkHash(float2 p)
            {
                float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float PtkNoise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(PtkHash(i), PtkHash(i + float2(1, 0)), f.x), lerp(PtkHash(i + float2(0, 1)), PtkHash(i + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float4x4 m = GetObjectToWorldMatrix();
                float size = m._m00, fade = m._m11, seed = m._m10 + input.card.z;
                o.light = max(0, float3(m._m02, m._m12, m._m22 - 1.0));

                float3 centre = input.positionOS.xyz + float3(m._m03, m._m13, m._m23);
                float3 toCamera = _WorldSpaceCameraPos - centre;
                float away = max(length(toCamera), 0.01);
                float3 forward = toCamera / away;
                float3 right = cross(float3(0, 1, 0), forward);
                right /= max(length(right), 0.001);
                float3 up = cross(forward, right);

                // Gone when the camera walks into it, and when far away.
                float opacity = fade * input.card.w * _Opacity * smoothstep(_Near, _Near * 3.0, away) * (1.0 - smoothstep(_Far * 0.6, _Far, away));
                float2 corner = (input.uv - 0.5) * input.card.xy * size;
                if (opacity < 0.004) corner = 0.0; // Collapsed: costs no pixels.

                float3 world = centre + right * corner.x + up * corner.y;
                o.positionCS = TransformWorldToHClip(world);
                o.uv.xy = input.uv * 2.0 - 1.0;
                float2 drift = _Time.y * _Drift * float2(1.0, 0.35);
                o.uv.zw = input.uv * float2(3.0, 2.0) + frac(seed * 7.31) * 57.0 + drift;
                o.data = float3(opacity, -TransformWorldToView(world).z, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                #if defined(SHADER_API_MOBILE)
                // A phone reads the clouds from the painted haze instead of working them out for every dot.
                float cloud = saturate((SAMPLE_TEXTURE2D(_PtkHaze, sampler_PtkHaze, input.uv.zw * 0.17).r * 0.65 + SAMPLE_TEXTURE2D(_PtkHaze, sampler_PtkHaze, input.uv.zw * 0.43 + _Time.y * _Drift * 0.16).r * 0.35 - 0.5) * 1.25 + 0.5);
                #else
                float cloud = PtkNoise(input.uv.zw) * 0.65 + PtkNoise(input.uv.zw * 2.7 + _Time.y * _Drift) * 0.35;
                #endif
                float core = saturate(1.0 - dot(input.uv.xy, input.uv.xy));
                float shape = core * core * smoothstep(0.15, 0.85, cloud + core * 0.25);
                shape *= lerp(0.1, 1.0, smoothstep(-0.7, -0.05, input.uv.y)); // thins out towards the ground, so that no edge shows there

                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                float soft = saturate((behind - input.data.y) * _Soft);

                float3 colour = (unity_FogColor.rgb * _Brighten + unity_AmbientSky.rgb * 0.35 + _MainLightColor.rgb * 0.035) * _Tint.rgb + input.light;
                return half4(MixFog(colour, input.data.z), min(0.8, shape * soft * input.data.x));
            }
            ENDHLSL
        }
    }
}
