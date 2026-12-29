// The commander's own arm and sword, close before the eye. Lit at their true place by the lamps and torches around, but drawn into the
// nearest sliver of the depth range, so they never cut into walls or trees.
Shader "ProtectTheKing/Sword"
{
    Properties
    {
        _BaseMap ("Palette", 2D) = "white" {}
        _GrainMap ("Stuffs", 2DArray) = "" {}
        _Trace ("Light of its own", Float) = 0.05
        _Softest ("Lights count as no nearer than this (m)", Float) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-50" }
        Pass
        {
            Name "Sword"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Stuff.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Trace;
                float _Softest;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 uv : TEXCOORD0; // zw: where it lies on its cloth, in metres
                half4 colour : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 uv : TEXCOORD2; // z: how much of a mirror it is
                float2 at : TEXCOORD3;
                half4 tint : TEXCOORD4; // a: the stuff
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                #if UNITY_REVERSED_Z
                    o.positionCS.z = o.positionCS.z * 0.08 + o.positionCS.w * 0.92;
                #else
                    o.positionCS.z = o.positionCS.z * 0.08 - o.positionCS.w * 0.92;
                #endif
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                // Steel, iron, mail and bright steel are columns 8 to 11 of the lowest row of the palette, gold is column 3 of the next.
                float column = floor(input.uv.x * 16), row = floor(input.uv.y * 4);
                float metal = (row == 0 && column >= 8 && column <= 11) || (row == 1 && column == 3) ? 1 : 0.08;
                if (row == 3 && column >= 6 && column <= 9) metal = 2; // what shines by itself
                o.uv = float3(input.uv.xy, metal);
                o.at = input.uv.zw;
                o.tint = half4(input.colour.rgb, StuffOf(input.uv.xy));
                return o;
            }

            void Shine(Light light, float3 n, float3 eye, float metal, inout float3 soft, inout float3 glint)
            {
                // The lantern hangs right beside the hand and must not burn it out.
                float3 colour = light.color * min(light.distanceAttenuation, 1 / (_Softest * _Softest));
                colour /= 1 + 0.3 * max(colour.r, max(colour.g, colour.b));
                float facing = dot(n, light.direction), mirror = saturate(dot(n, normalize(light.direction + eye)));
                soft += colour * saturate(facing * 0.8 + 0.2);
                glint += colour * (pow(mirror, 28) * 1.5 + pow(mirror, 5) * 0.22) * metal * saturate(facing * 4 + 0.5);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = Direction(input.normalWS), eye = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float metal = input.uv.z;
                float3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb * input.tint.rgb;
                if (metal > 1.5) return half4(colour * 1.35 + 0.05, 1);
                Grained g = Weave(input.at, input.tint.a);
                n = Leaned(n, input.positionWS, input.at, g.lean.xy);
                colour *= g.light;
                metal *= 0.6 + g.shine * 0.55;
                float3 soft = SampleSH(n), glint = SampleSH(reflect(-eye, n)) * metal * 1.5;
                Shine(GetMainLight(), n, eye, metal, soft, glint);
                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = input.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                    uint count = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(count)
                        Shine(GetAdditionalLight(lightIndex, input.positionWS), n, eye, metal, soft, glint);
                    LIGHT_LOOP_END
                #endif
                return half4(min(colour * (soft + _Trace) + glint * lerp(1, colour * 1.6, 0.6), 12), 1);
            }
            ENDHLSL
        }

        // For the pictures in the shop. They are drawn outside of any camera, where a phone knows no lights: so it brings its own.
        Pass
        {
            Name "Picture"
            Tags { "LightMode" = "Picture" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Trace;
                float _Softest;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(input.positionOS.xyz));
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS + 1e-5), colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                n.z = -abs(n.z); // towards the one who looks
                float lit = saturate(dot(n, normalize(float3(-0.45, 0.75, -0.5)))), glint = pow(saturate(dot(n, normalize(float3(-0.25, 0.45, -0.86)))), 24);
                return half4(colour * (0.55 + 0.75 * lit) + glint * 0.16, 1);
            }
            ENDHLSL
        }
    }
}
