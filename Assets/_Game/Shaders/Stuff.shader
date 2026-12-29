// Everything that is drawn by hand with the palette: people, horses, carts, creatures and tools.
// Like URP's Simple Lit with as much of it as this game uses, and with stuffs that show their threads, see Stuff.hlsl.
Shader "ProtectTheKing/Stuff"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _GrainMap ("Stuffs", 2DArray) = "" {}
        [HDR] _EmissionColor ("Own light", Color) = (0, 0, 0)
        [NoScaleOffset] _EmissionMap ("Own light by colour", 2D) = "white" {}
        [HideInInspector] _SpecColor ("", Color) = (0, 0, 0, 0)
        [HideInInspector] _Cutoff ("", Float) = 0.5
        [HideInInspector] _Surface ("", Float) = 0
        [HideInInspector] _Cull ("", Float) = 2
        [HideInInspector] _ZWrite ("", Float) = 1
        [HideInInspector] _BumpMap ("", 2D) = "bump" {}
        [HideInInspector] _SpecGlossMap ("", 2D) = "white" {}
        [HideInInspector] _MainTex ("", 2D) = "white" {}
        [HideInInspector] _Color ("", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "SimpleLit" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _EMISSION
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #define _SPECULAR_COLOR 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Stuff.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv : TEXCOORD0; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 colour : TEXCOORD3; // a: fog
                nointerpolation float stuff : TEXCOORD4;
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3 light : TEXCOORD5;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                o.world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(input.normalOS);
                o.uv = input.uv;
                o.stuff = StuffOf(input.uv.xy);
                #if defined(_FOG_FRAGMENT)
                o.colour = half4(input.colour.rgb, 0);
                #else
                o.colour = half4(input.colour.rgb, ComputeFogFactor(o.positionCS.z));
                #endif
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                o.light = VertexLighting(o.world, o.normal);
                #endif
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Grained g = Weave(input.uv.zw, input.stuff);
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb * _BaseColor.rgb * input.colour.rgb;
                half metal = step(3.5, input.stuff) * step(input.stuff, 5.5), skin = step(input.stuff, 0.5), soft = step(0.5, input.stuff) * step(input.stuff, 2.5);

                InputData data = (InputData)0;
                data.positionWS = input.world;
                data.positionCS = input.positionCS;
                data.normalWS = Leaned(normalize(input.normal), input.world, input.uv.zw, g.lean.xy);
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.world);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1, 1, 1, 1);
                data.bakedGI = SampleSH(data.normalWS);
                data.fogCoord = InitializeInputDataFog(float4(input.world, 1), input.colour.a);
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                data.vertexLighting = input.light;
                #endif

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = paint * g.light;
                surface.alpha = 1;
                surface.occlusion = 1;
                surface.specular = lerp(half3(1, 1, 1), paint * 1.6 + 0.15, metal) * g.shine;
                surface.smoothness = metal * 0.28 + 0.36;
                #ifdef _EMISSION
                surface.emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv.xy).rgb * _EmissionColor.rgb;
                #endif
                // The rim: fluff and thin skin catch light from behind, metal mirrors the sky.
                half facing = saturate(dot(data.normalWS, data.viewDirectionWS)), rim = (1 - facing) * (1 - facing) * (1 - facing);
                surface.emission += data.bakedGI * paint * (rim * (soft * 0.9 + skin * 0.7));
                surface.emission += SampleSH(reflect(-data.viewDirectionWS, data.normalWS)) * surface.specular * (0.35 + rim);

                half4 colour = UniversalFragmentBlinnPhong(data, surface);
                return half4(MixFog(colour.rgb, data.fogCoord), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Simple Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Simple Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Simple Lit/DepthNormals"
    }
    Fallback "Universal Render Pipeline/Simple Lit"
}
