// A half see-through body: bright at its edges, thin where its palette shade is dark, gone towards the ground.
// The renderer's user value says how much of it has vanished: 0 = all there, 65535 = nothing left.
// A first pass writes only depth, so that it never shows its own inside.
Shader "ProtectTheKing/Ghost"
{
    Properties
    {
        _BaseMap ("Palette", 2D) = "white" {}
        _Glow ("Its own light", Color) = (0.36, 0.56, 0.68, 1)
        _Shine ("Strength of its own light", Float) = 0.16
        _Edge ("Strength of the edges", Float) = 0.42
        _Low ("Gone below this height", Float) = 0.05
        _High ("Full from this height", Float) = 1.05
    }
    SubShader
    {
        // After the mist cards behind it, before its eyes and the glow of lamps.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+25" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _Glow;
            float _Shine;
            float _Edge;
            float _Low;
            float _High;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float4 body : TEXCOORD1; // place as seen from its feet, how much has vanished
            float3 positionWS : TEXCOORD2;
            float3 normalWS : TEXCOORD3;
        };

        Varyings Vert(Attributes input)
        {
            Varyings o;
            float gone = (unity_RendererUserValue & 0xFFFF) / 65535.0;
            o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            o.normalWS = TransformObjectToWorldNormal(input.normalOS);
            float4x4 m = GetObjectToWorldMatrix();
            o.body = float4(o.positionWS - float3(m._m03, m._m13, m._m23), gone);
            o.positionCS = gone > 0.995 ? float4(2, 2, 2, 1) : TransformWorldToHClip(o.positionWS);
            o.uv = input.uv;
            return o;
        }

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

        // x: opacity, y: how near this place is to vanishing, z: 1 for the black of eyes and mouth.
        half3 Presence(Varyings input)
        {
            float shade = frac(input.uv.y * 4.0) * 16.0 / 15.0 - 0.033;
            float ink = floor(input.uv.x * 16.0) + 16.0 * floor(input.uv.y * 4.0);
            half deep = ink == 51.0;
            half there = smoothstep(0.02, 0.42, shade) * (0.38 + 0.5 * smoothstep(0.45, 0.85, shade));
            // Skin stays solid in the shade; cloth and hair get thin.
            there = ink == 42.0 ? max(there, 0.82) : there;
            there = lerp(there, 0.97, deep);
            float mist = PtkNoise(float2(input.body.x + input.body.z * 0.8, input.body.y * 0.7 - _Time.y * 0.25) * 7.0);
            there *= saturate((input.body.y - _Low + (mist - 0.5) * 0.35) / (_High - _Low));
            there *= 1.0 - 0.6 * input.body.w;
            // While little of her is missing she only pales; then she comes apart in flakes.
            float torn = saturate(input.body.w * 1.25 - 0.25);
            float left = mist * 0.65 + PtkNoise(float2(input.body.x - input.body.z, input.body.y) * 19.0) * 0.35 - 0.1 - torn * 0.8;
            there *= torn > 0.0 ? smoothstep(0.0, 0.16, left) : 1.0;
            return half3(there, torn > 0.0 ? 1.0 - smoothstep(0.0, 0.2, left) : 0.0, deep);
        }
        ENDHLSL

        Pass
        {
            Name "GhostDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings input) : SV_Target
            {
                clip(Presence(input).x - 0.06);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Ghost"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            half4 Frag(Varyings input) : SV_Target
            {
                half3 presence = Presence(input);
                clip(presence.x - 0.01);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                albedo = lerp(albedo, dot(albedo, 0.333) * half3(0.78, 1.0, 1.12), 0.75) * 0.68; // drowned
                float3 normal = normalize(input.normalWS + 1e-5), view = GetWorldSpaceViewDir(input.positionWS);
                float away = length(view);
                half rim = 1.0 - saturate(dot(normal, view / away));
                rim *= rim;

                // Light goes half through it: also its dark side is a little lit.
                half3 light = lerp(unity_AmbientGround.rgb, unity_AmbientSky.rgb, normal.y * 0.5 + 0.5) + _MainLightColor.rgb * saturate(dot(normal, _MainLightPosition.xyz) * 0.6 + 0.4);
                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    light += lamp.color * (min(lamp.distanceAttenuation, 1.5) * saturate(dot(normal, lamp.direction) * 0.6 + 0.4));
                LIGHT_LOOP_END
                #endif

                light = lerp(light, dot(light, 0.333), 0.45); // even warm light turns pale on her
                half3 colour = albedo * light + _Glow.rgb * (albedo * _Shine + rim * _Edge * (1.0 - presence.z) * presence.x + presence.y * 0.5);
                float fog = ComputeFogFactorZ0ToFar(-TransformWorldToView(input.positionWS).z);
                return half4(MixFog(colour, fog), saturate(presence.x * (1.0 + rim * 0.5)));
            }
            ENDHLSL
        }
    }
}
