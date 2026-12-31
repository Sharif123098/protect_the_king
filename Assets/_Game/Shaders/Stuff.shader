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
                float3 normal : TEXCOORD2;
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
                // Only creatures say this about themselves, see CreatureBody.Notice: how much they stand out (0 for everything else), and which way their hide leans.
                uint told = unity_RendererUserValue;
                half beast = (told & 255) / 255.0, hide = ((told >> 8) & 255) / 255.0;
                Grained g = Weave(input.uv.zw, input.stuff);
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb * _BaseColor.rgb * input.colour.rgb;
                half metal = step(3.5, input.stuff) * step(input.stuff, 5.5), skin = step(input.stuff, 0.5), soft = step(0.5, input.stuff) * step(input.stuff, 2.5);

                InputData data = (InputData)0;
                data.positionWS = input.world;
                data.positionCS = input.positionCS;
                data.normalWS = Leaned(Direction(input.normal), input.world, input.uv.zw, g.lean.xy);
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
                surface.albedo = lerp(surface.albedo, (surface.albedo * 1.7 + 0.026) * lerp(half3(1.12, 0.97, 0.84), half3(0.88, 1.02, 1.12), hide), beast);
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

                // The night lies on a creature as a thin edge from above, and a trace of it on the hide, so that its form can be read where no lamp is.
                half above = data.normalWS.y * 0.5 + 0.5;
                surface.emission += beast * ((1 - facing) * (1 - facing) * (0.25 + 0.75 * above) * half3(0.045, 0.056, 0.07) + surface.albedo * (0.06 + 0.12 * above));

                half4 colour = UniversalFragmentBlinnPhong(data, surface);
                half3 seen = min(colour.rgb, 12); // a lamp right beside a thing must not blind the glow
                float3 off = input.world - GetCameraPositionWS();
                return half4(lerp(MixFog(seen, data.fogCoord), seen, beast * 0.5 * saturate(1.25 - dot(off, off) * 0.002)), 1); // near by, fog hides what attacks a little less
            }
            ENDHLSL
        }
        // Passes of its own: with passes borrowed by UsePass a phone throws the whole shader away and draws everything black.
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/SimpleLitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Simple Lit"
}
