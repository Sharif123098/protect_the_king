// Trees, rocks and carved things of the open land. Their models only have flat colours from a palette, so this lays leaves, bark, stone and moss over them,
// from the tiles that GroundPainter paints. What a spot is follows from its colour, or from _DetailAlbedoMapScale: 0 by colour, 1 stone, 2 bark and wood, 3 bone, 4 earth.
// It uses the properties of URP's Lit, so that its other passes can be borrowed. _DetailNormalMapScale above 1.5: a crown of leaves, ragged at its edge (see ForestRenderer).
Shader "ProtectTheKing/Land"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _GroundLitter ("Tiles", 2DArray) = "" {}
        _DetailAlbedoMapScale ("Made of", Float) = 0
        _DetailNormalMapScale ("Crown", Float) = 1
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
        [HideInInspector] _Cutoff ("", Float) = 0.5
        [HideInInspector] _Metallic ("", Float) = 0
        [HideInInspector] _BumpScale ("", Float) = 1
        [HideInInspector] _Parallax ("", Float) = 0.005
        [HideInInspector] _OcclusionStrength ("", Float) = 1
        [HideInInspector] _ClearCoatMask ("", Float) = 0
        [HideInInspector] _ClearCoatSmoothness ("", Float) = 0
        [HideInInspector] _SpecColor ("", Color) = (0.2, 0.2, 0.2)
        [HideInInspector] _EmissionColor ("", Color) = (0, 0, 0)
        [HideInInspector] _Surface ("", Float) = 0
        [HideInInspector] _Cull ("", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #define _SPECULAR_COLOR 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D_ARRAY(_GroundLitter); SAMPLER(sampler_GroundLitter);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0; // z: fog
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 own : TEXCOORD3;    // the place on the thing itself, in metres, so that nothing swims when it moves
                float3 facing : TEXCOORD4;  // its normal in the same space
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
                float4x4 m = GetObjectToWorldMatrix();
                o.own = input.positionOS.xyz * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22));
                o.facing = input.normalOS;
                o.uv = float3(TRANSFORM_TEX(input.uv, _BaseMap), 0);
                #if !defined(_FOG_FRAGMENT)
                o.uv.z = ComputeFogFactor(o.positionCS.z);
                #endif
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                o.light = VertexLighting(o.world, o.normal);
                #endif
                return o;
            }

            // normalize() makes no number out of a direction of no length, and the glow spreads one such dot over half the screen.
            float3 Direction(float3 way) { float size = dot(way, way); return size > 1e-8 ? way * rsqrt(size) : float3(0, 1, 0); }

            half4 Tile(float2 at, half slice) { return SAMPLE_TEXTURE2D_ARRAY(_GroundLitter, sampler_GroundLitter, at, slice); }

            // tiles a metre, of the second look; lean; contrast -- stone, bark, bone, earth, leaves
            static const half4 LandLook[5] = { half4(0.62, 0.17, 0.85, 1.0), half4(0.95, 0.31, 1.0, 1.1), half4(1.7, 0.4, 0.35, 0.55), half4(1.1, 0.23, 0.6, 0.8), half4(1.05, 0.29, 1.15, 1.35) };

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 raw = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv.xy).rgb, paint = max(raw, half3(0.034, 0.03, 0.026)) * _BaseColor.rgb; // pitch black would only be a hole
                float3 own = input.own;
                half3 n = Direction(input.facing), size = abs(n);
                // The side that faces most decides how the tile lies; bark and drips run upwards.
                float2 at; half3 u, v;
                if (size.y > max(size.x, size.z) * 1.2) { at = own.xz; u = half3(1, 0, 0); v = half3(0, 0, 1); }
                else if (size.x > size.z) { at = own.zy + float2(0.37, 0); u = half3(0, 0, 1); v = half3(0, 1, 0); }
                else { at = own.xy; u = half3(1, 0, 0); v = half3(0, 1, 0); }

                int kind = (int)(_DetailAlbedoMapScale + 0.5) - 1;
                if (kind < 0)
                {
                    half3 root = sqrt(raw);
                    kind = max(root.r, root.g) < 0.17 ? 1 : root.b < root.g * 0.84 && root.g > root.r * 0.92 ? 4 : root.r > root.g * 1.05 ? 1 : 0;
                }
                bool leaves = kind == 4;
                half slice = leaves ? 7 : kind == 1 ? 8 : kind == 3 ? 2 : 9;
                half4 look = LandLook[kind];
                float2 bend = (Tile(at * 0.11, 6).rg - 0.5) * 0.3; // no tile repeats straight
                half4 fine = Tile(at * look.x + bend, slice), broad = Tile(float2(at.x * 0.94 + at.y * (leaves ? 0.34 : 0), at.y) * look.y + bend * 0.5, slice), cloud = Tile(own.xz * 0.19 + own.y * 0.13, 6);
                half3 normal = Direction(input.normal), eye = GetWorldSpaceNormalizeViewDir(input.world);
                half open = dot(normal, eye);
                // The edge of a crown is ragged: between its leaves one sees through.
                if (leaves && _DetailNormalMapScale > 1.5) clip(fine.a * 0.7 + broad.a * 0.3 - saturate(1 - open * 1.9) * 0.8);

                half2 lean = (fine.rg * 2 - 1) * look.z + (broad.rg * 2 - 1) * look.z * 0.8;
                float3 pushed = TransformObjectToWorldDir(u * lean.x + v * lean.y, false);
                normal = Direction(normal + pushed * rsqrt(max(1e-6, dot(TransformObjectToWorldDir(u, false), TransformObjectToWorldDir(u, false)))));

                half tone = (0.5 + fine.b) * (0.62 + 0.76 * broad.b), deep = lerp(0.32, 1, fine.a) * lerp(0.6, 1, broad.a);
                half shade = lerp(1, tone * deep * 1.25, min(1, look.w * 0.85)) * (0.74 + 0.52 * cloud.a);
                half3 colour = paint * shade;
                // Leaves differ in colour, some have turned; stone is stained.
                if (leaves) colour *= lerp(half3(0.78, 1.08, 0.7), half3(1.5, 1.02, 0.62), saturate(cloud.g * 0.65 + (fine.b - 0.5) * 0.7));
                else colour *= lerp(half3(1.12, 1, 0.88), half3(0.86, 0.98, 1.08), cloud.g);
                // Moss grows on what looks up and on the weather side.
                if (kind < 2)
                {
                    half moss = saturate((normal.y * 0.8 + normal.x * 0.3 + cloud.r * 1.2 + fine.b * 0.4 - 1.25) * 2.2);
                    colour = lerp(colour, half3(0.05, 0.075, 0.018) * (0.6 + 1.1 * fine.b), moss * 0.85);
                }

                InputData data = (InputData)0;
                data.positionWS = input.world;
                data.positionCS = input.positionCS;
                data.normalWS = normal;
                data.viewDirectionWS = eye;
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1, 1, 1, 1);
                data.bakedGI = SampleSH(normal);
                data.fogCoord = InitializeInputDataFog(float4(input.world, 1), input.uv.z);
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                data.vertexLighting = input.light;
                #endif
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = colour;
                surface.alpha = 1;
                surface.occlusion = deep;
                surface.specular = (leaves ? 0.10 : 0.07) * fine.a;
                surface.smoothness = leaves ? 0.42 : 0.3;
                // Light shines through thin leaves.
                if (leaves) surface.emission = data.bakedGI * colour * saturate(1 - open) * 0.5;
                half4 result = UniversalFragmentBlinnPhong(data, surface);
                return half4(MixFog(min(result.rgb, 12), data.fogCoord), 1);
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
    Fallback "Universal Render Pipeline/Lit"
}
