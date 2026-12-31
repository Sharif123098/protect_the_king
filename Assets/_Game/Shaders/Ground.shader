// The usual URP terrain, but its colour and wetness change from place to place: _GroundTint covers the whole map (colour / 2, alpha = wetness).
// So every stretch of road can have its own ground without more texture layers, which would need a second pass.
Shader "ProtectTheKing/Ground"
{
    Properties
    {
        [HideInInspector] [ToggleUI] _EnableHeightBlend("EnableHeightBlend", Float) = 0.0
        _HeightTransition("Height Transition", Range(0, 1.0)) = 0.0
        [HideInInspector] [PerRendererData] _NumLayersCount ("Total Layer Count", Float) = 1.0
        [HideInInspector] _Control("Control (RGBA)", 2D) = "red" {}
        [HideInInspector] _Splat3("Layer 3 (A)", 2D) = "grey" {}
        [HideInInspector] _Splat2("Layer 2 (B)", 2D) = "grey" {}
        [HideInInspector] _Splat1("Layer 1 (G)", 2D) = "grey" {}
        [HideInInspector] _Splat0("Layer 0 (R)", 2D) = "grey" {}
        [HideInInspector] _Normal3("Normal 3 (A)", 2D) = "bump" {}
        [HideInInspector] _Normal2("Normal 2 (B)", 2D) = "bump" {}
        [HideInInspector] _Normal1("Normal 1 (G)", 2D) = "bump" {}
        [HideInInspector] _Normal0("Normal 0 (R)", 2D) = "bump" {}
        [HideInInspector] _Mask3("Mask 3 (A)", 2D) = "grey" {}
        [HideInInspector] _Mask2("Mask 2 (B)", 2D) = "grey" {}
        [HideInInspector] _Mask1("Mask 1 (G)", 2D) = "grey" {}
        [HideInInspector] _Mask0("Mask 0 (R)", 2D) = "grey" {}
        [HideInInspector][Gamma] _Metallic0("Metallic 0", Range(0.0, 1.0)) = 0.0
        [HideInInspector][Gamma] _Metallic1("Metallic 1", Range(0.0, 1.0)) = 0.0
        [HideInInspector][Gamma] _Metallic2("Metallic 2", Range(0.0, 1.0)) = 0.0
        [HideInInspector][Gamma] _Metallic3("Metallic 3", Range(0.0, 1.0)) = 0.0
        [HideInInspector] _Smoothness0("Smoothness 0", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _Smoothness1("Smoothness 1", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _Smoothness2("Smoothness 2", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _Smoothness3("Smoothness 3", Range(0.0, 1.0)) = 0.5
        [HideInInspector] _MainTex("BaseMap (RGB)", 2D) = "grey" {}
        [HideInInspector] _BaseColor("Main Color", Color) = (1,1,1,1)
        [HideInInspector] _TerrainHolesTexture("Holes Map (RGB)", 2D) = "white" {}
        [ToggleUI] _EnableInstancedPerPixelNormal("Enable Instanced per-pixel normal", Float) = 1.0
        [NoScaleOffset] _GroundTint ("Colour of the land", 2D) = "grey" {}
        [NoScaleOffset] _GroundWays ("Metres to the road, kind of road", 2D) = "black" {}
        [NoScaleOffset] _GroundKinds ("What lies about", 2D) = "black" {}
        [NoScaleOffset] _GroundLitter ("Leaves, needles, stones, moss, tracks, cobbles, clouds", 2DArray) = "" {}
    }

    HLSLINCLUDE
    #pragma multi_compile_fragment __ _ALPHATEST_ON
    ENDHLSL

    SubShader
    {
        Tags { "Queue" = "Geometry-100" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "False" "TerrainCompatible" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex SplatmapVert
            #pragma fragment SplatmapFragment

            #define _METALLICSPECGLOSSMAP 1
            #define _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A 1

            // Only what this game uses: no shadows, light maps or decals.
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            // No EVALUATE_SH_VERTEX here: on phones the bumpy terrain of URP never fills in the light of the corners, and the ground would get no light from the sky.
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #pragma shader_feature_local_fragment _TERRAIN_BLEND_HEIGHT
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _MASKMAP
            #pragma shader_feature_local _TERRAIN_INSTANCED_PERPIXEL_NORMAL

            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_GroundTint); SAMPLER(sampler_GroundTint);
            static const float2 PtkMap = float2(2000.0, 2000.0); // size of the world, see WorldLayout

            TEXTURE2D(_GroundWays); SAMPLER(sampler_GroundWays);
            TEXTURE2D(_GroundKinds); SAMPLER(sampler_GroundKinds);
            TEXTURE2D_ARRAY(_GroundLitter); SAMPLER(sampler_GroundLitter);

            // dark and bright tone of: leaves, needles, stones, moss, tracks, cobbles
            static const half3 LitterDark[6] = { half3(0.085, 0.042, 0.018), half3(0.075, 0.04, 0.02), half3(0.09, 0.088, 0.085), half3(0.028, 0.045, 0.014), half3(0.03, 0.022, 0.015), half3(0.075, 0.075, 0.08) };
            static const half3 LitterBright[6] = { half3(0.42, 0.2, 0.06), half3(0.27, 0.15, 0.07), half3(0.36, 0.34, 0.31), half3(0.13, 0.19, 0.055), half3(0.2, 0.145, 0.095), half3(0.3, 0.29, 0.28) };

            // Two pictures of the whole land, see RealmGround.cs: the colour of the ground in the realms, and what lies upon it there, as snow. a: how much
            TEXTURE2D(_PtkRealmSoil); TEXTURE2D(_PtkRealmCover); SAMPLER(sampler_PtkRealmSoil);
            float _PtkRealmNear; // 0: none is near, and nobody has to look

            half4 Lying(float2 at, float2 dx, float2 dy, float slice) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_GroundLitter, sampler_GroundLitter, at, slice, dx, dy); }

            half4 PtkGround(InputData inputData, half3 albedo, half metallic, half3 specular, half smoothness, half occlusion, half3 emission, half alpha)
            {
                float2 at = inputData.positionWS.xz, dx = ddx(at), dy = ddy(at);
                half4 land = SAMPLE_TEXTURE2D(_GroundTint, sampler_GroundTint, at / PtkMap), kinds = SAMPLE_TEXTURE2D(_GroundKinds, sampler_GroundKinds, at / PtkMap);
                float2 way = SAMPLE_TEXTURE2D(_GroundWays, sampler_GroundWays, at / PtkMap).rg;
                half flat = saturate(inputData.normalWS.y * 5.0 - 3.6), wet = land.a;
                // Clouds of two sizes break up the tiles of the grass and the earth.
                half4 far = SAMPLE_TEXTURE2D_ARRAY(_GroundLitter, sampler_GroundLitter, at * 0.031, 6), near = SAMPLE_TEXTURE2D_ARRAY(_GroundLitter, sampler_GroundLitter, float2(at.y - at.x * 0.3, at.x + at.y * 0.3) * 0.127, 6);
                albedo *= (0.66 + 0.68 * far.a) * (0.76 + 0.48 * near.a) * lerp(half3(1.1, 1.0, 0.86), half3(0.9, 1.02, 1.08), far.g);

                half road = 1 - smoothstep(1.3, 2.7, abs(way.x) + (near.r - 0.5) * 1.3);
                // What lies here: the kind that is commonest in this wood, or in this spot of it.
                half4 heaps = kinds * (0.3 + 0.8 * far + 0.6 * near.gbar - 0.25);
                heaps.r += 0.25 * kinds.r * smoothstep(1.2, 2.2, abs(way.x)) * (1 - smoothstep(2.4, 4.2, abs(way.x))); // the wheels push leaves aside
                float slice = 0; half much = heaps.r;
                if (heaps.g > much) { much = heaps.g; slice = 1; }
                if (heaps.b > much) { much = heaps.b; slice = 2; }
                if (heaps.a > much) { much = heaps.a; slice = 3; }
                much = saturate(much * 1.9 - 0.12);
                // The road itself: trodden earth, gravel, or what is left of the old paving.
                half paved = saturate((way.y + (near.b - 0.5) * 0.9 - 0.62) * 5.0), gravel = saturate((way.y + (far.b - 0.5) * 0.5 - 0.3) * 3.0);
                if (road > 0.45) { if (paved > 0.4) { slice = 5; much = saturate(paved * 1.6 - 0.2); } else if (gravel > near.g) { slice = 2; much = gravel; } else if (much < 0.75 || near.g > 0.4) { slice = 4; much = 0.9; } else much *= 0.8; }
                half2 lean = 0;
                float3 seen = inputData.positionWS - GetCameraPositionWS();
                half close = saturate(1.6 - dot(seen, seen) / 900.0);
                half4 lies;
                UNITY_BRANCH if (close > 0)
                {
                    // Two layers, one of them turned and of another size.
                    float2 turned = float2(at.x * 0.51 - at.y * 0.41, at.x * 0.41 + at.y * 0.51) + 0.37;
                    lies = Lying(at * 0.71, dx * 0.71, dy * 0.71, slice);
                    if (slice < 3.5)
                    {
                        half4 more = Lying(turned, dx * 0.65, dy * 0.65, slice);
                        lies = more.a > lies.a + near.r - 0.4 ? more : lies;
                    }
                    lean = (lies.rg * 2 - 1) * close;
                }
                else lies = half4(0.5, 0.5, 0.45, 0.5);
                int s = (int)slice;
                half covers = lies.a * much * lerp(0.55, 1, flat) * smoothstep(0.2, 0.55, much + near.r * 0.35);
                half3 litter = lerp(LitterDark[s], LitterBright[s], lies.b * (0.75 + 0.5 * near.b));
                albedo = lerp(albedo, litter, covers * 0.9);

                // Wheel ruts, with water standing in them where the land is wet.
                half wander = (near.a - 0.5) * 0.22, side = abs(way.x + wander) - 0.76, deep = exp(-side * side * 70.0) * saturate(1.3 - paved * 1.4 - 0.55 * gravel) * (0.35 + 0.9 * far.r) * flat;
                // Which way the road lies: over half a metre, as the card reads the map only in steps of a centimetre.
                float3 out3 = 0;
                UNITY_BRANCH if (deep > 0.01)
                {
                    out3.x = SAMPLE_TEXTURE2D_LOD(_GroundWays, sampler_GroundWays, (at + float2(0.5, 0)) / PtkMap, 0).r - way.x;
                    out3.z = SAMPLE_TEXTURE2D_LOD(_GroundWays, sampler_GroundWays, (at + float2(0, 0.5)) / PtkMap, 0).r - way.x;
                    // Where roads meet, the distance does not grow evenly: there all wheels cross, and no rut is left.
                    float even = sqrt(max(1e-6, dot(out3, out3)));
                    out3 /= even;
                    deep *= smoothstep(0.34, 0.45, even) * (1 - smoothstep(0.56, 0.7, even));
                }
                half3 realmSoil = 1; half4 lying = 0;
                UNITY_BRANCH if (_PtkRealmNear > 0)
                {
                    half4 soil = SAMPLE_TEXTURE2D_LOD(_PtkRealmSoil, sampler_PtkRealmSoil, at / PtkMap, 0);
                    lying = SAMPLE_TEXTURE2D_LOD(_PtkRealmCover, sampler_PtkRealmSoil, at / PtkMap, 0);
                    // It comes in patches, first a few, then more and larger ones.
                    half where = saturate(0.55 * far.b + 0.3 * near.b + 0.15 * near.r);
                    realmSoil = lerp(half3(1, 1, 1), soil.rgb, saturate((soil.a * 1.8 - where) * 1.25));
                    lying *= saturate((soil.a * 1.3 - where) * 3.4);
                }
                half puddle = saturate((wet * 0.9 + far.b * 0.8 + deep * 0.75 - 1.12 + road * 0.22 - paved * 0.3) * 5.0) * flat * saturate(road * 1.4 + wet - 0.35);
                albedo *= (1 - 0.45 * saturate(deep)) * realmSoil;
                half slope = -side * 16.0 * deep * sign(way.x + wander) * (1 - puddle);
                float3 normal = inputData.normalWS + float3(lean.x, 0, lean.y) * (0.95 * much * (1 - puddle)) - out3 * clamp(slope, -0.9, 0.9);
                normal = normalize(lerp(normal, float3(0, 1, 0), puddle * 0.92));
                inputData.bakedGI *= 1 + clamp(dot(normal.xz - inputData.normalWS.xz, float2(0.45, 0.35)), -0.45, 0.6);
                inputData.normalWS = normal;

                albedo *= lerp(half3(1, 1, 1), land.rgb * 2.0, 0.85) * (1.0 - 0.45 * max(wet, puddle * 0.9));
                // Snow, petals, ash: over everything, thinner on the road, and one still sees what is below by its lights and darks.
                half strewn = lying.a * saturate(1.05 - 0.5 * road + (far.b - 0.5) * 0.9) * (1 - 0.8 * puddle);
                albedo = lerp(albedo, lying.rgb / max(lying.a, 0.004) * (0.62 + 1.6 * saturate(dot(albedo, half3(0.3, 0.5, 0.2)))), saturate(strewn));
                smoothness = lerp(smoothness, 0.72, wet * saturate(normal.y * 6.0 - 5.0));
                smoothness = lerp(smoothness, 0.93, puddle);
                // Where the unevenness is finer than the dots of the screen the shine is spread out: it would else glitter like foil, on phones above all.
                float3 turnX = ddx(normal), turnY = ddy(normal);
                float rough = (1.0 - smoothness) * (1.0 - smoothness);
                smoothness = 1.0 - sqrt(sqrt(saturate(rough * rough + min(0.5 * (dot(turnX, turnX) + dot(turnY, turnY)), 0.35))));
                occlusion *= 1 - 0.35 * saturate(deep) * (1 - puddle);
                half4 lit = UniversalFragmentPBR(inputData, albedo, metallic, specular, smoothness, occlusion, emission, alpha);
                return half4(min(lit.rgb, 12), lit.a); // the mirror of a lamp in a puddle would else be hundreds of times white
            }
            #define UniversalFragmentPBR PtkGround
            #include "Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl"
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Terrain/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Terrain/Lit/DepthNormals"
        UsePass "Universal Render Pipeline/Terrain/Lit/SceneSelectionPass"
        UsePass "Hidden/Nature/Terrain/Utilities/PICKING"
    }
    Dependency "AddPassShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Add Pass)"
    Dependency "BaseMapShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Base Pass)"
    Dependency "BaseMapGenShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"

    Fallback "Hidden/Universal Render Pipeline/FallbackError"
}
