// Everything that stands in a realm instead of trees: crystals, mushrooms, basalt, glowing cracks, and the roof of the cave.
// The corner colour is the paint, its alpha how much of that paint shines by itself. That is no lamp: it costs nothing and never counts against the few lamps of a phone.
Shader "ProtectTheKing/Realm"
{
    Properties
    {
        _Glow ("Strength of the own light", Float) = 2
        _Pulse ("How fast it breathes", Float) = 0.7
        _Near ("How much brighter beside the eye", Float) = 0
        _Grainy ("How much the stuff shows", Float) = 1.25
        _Shine ("How much it mirrors", Float) = 0
        [NoScaleOffset] _GrainMap ("Stuffs", 2DArray) = "" {}
        _Slice ("Which stuff", Float) = 12
        [HideInInspector] _Cull ("", Float) = 2
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        float _Glow, _Pulse, _Near, _Grainy, _Shine, _Slice, _Cull;
    CBUFFER_END
    // normalize() makes no number out of a direction of no length, and the glow spreads one such dot over half the screen.
    float3 Direction(float3 way) { float size = dot(way, way); return size > 1e-8 ? way * rsqrt(size) : float3(0, 1, 0); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D_ARRAY(_GrainMap); SAMPLER(sampler_GrainMap);
            float4 _PtkRealmDark; // a place that swallows light, and its reach
            float _PtkRealmGlow;
            TEXTURE2D(_PtkRealmSoil); SAMPLER(sampler_PtkRealmSoil); // a: how much of a realm is there, see RealmGround.cs

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 colour : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                half4 colour : TEXCOORD2;
                half2 more : TEXCOORD3; // own light, fog
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                half3 light : TEXCOORD4;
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
                o.colour = input.colour;
                // Each breathes at its own time; the nearer the eye, the brighter; and none where the dark is.
                float breath = 0.8 + 0.2 * sin(_Time.y * _Pulse + o.world.x * 0.31 + o.world.z * 0.43);
                float3 off = o.world - _WorldSpaceCameraPos;
                float beside = 1 + _Near * exp(-dot(off, off) / 70.0);
                float3 dark = o.world - _PtkRealmDark.xyz;
                float left = _PtkRealmDark.w > 0.01 ? lerp(0.03, 1.0, smoothstep(_PtkRealmDark.w * 0.7, _PtkRealmDark.w, length(dark))) : 1;
                o.more.x = _Glow * breath * beside * left * max(_PtkRealmGlow, 0) * lerp(0.4, 1.0, SAMPLE_TEXTURE2D_LOD(_PtkRealmSoil, sampler_PtkRealmSoil, o.world.xz / 2000.0, 0).a); // the first ones in the old jungle are still weak
                #if defined(_FOG_FRAGMENT)
                o.more.y = 0;
                #else
                o.more.y = ComputeFogFactor(o.positionCS.z);
                #endif
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                o.light = VertexLighting(o.world, Direction(o.normal));
                #endif
                return o;
            }

            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 normal = Direction(input.normal);
                if (!front) normal = -normal;
                // The stuff is laid on from the side it faces most, so no mesh needs coordinates of its own.
                float3 a = abs(normal);
                float2 at = a.y > a.x && a.y > a.z ? input.world.xz : a.x > a.z ? input.world.zy : input.world.xy;
                half fine = SAMPLE_TEXTURE2D_ARRAY(_GrainMap, sampler_GrainMap, at * 1.15, _Slice).b, broad = SAMPLE_TEXTURE2D_ARRAY(_GrainMap, sampler_GrainMap, at.yx * 0.31 + 0.31, 18).b;
                half light = max(0.15, (1 + (fine * 2 - 1) * _Grainy) * (1 + (broad * 2 - 1) * _Grainy * 0.9));

                InputData data = (InputData)0;
                data.positionWS = input.world;
                data.positionCS = input.positionCS;
                data.normalWS = normal;
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.world);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.shadowMask = half4(1, 1, 1, 1);
                data.bakedGI = SampleSH(normal);
                data.fogCoord = InitializeInputDataFog(float4(input.world, 1), input.more.y);
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                data.vertexLighting = input.light;
                #endif

                half facing = saturate(dot(normal, data.viewDirectionWS)), rim = (1 - facing) * (1 - facing);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = input.colour.rgb * light * (1 - 0.88 * input.colour.a); // what shines by itself keeps its colour under a torch
                surface.alpha = 1;
                surface.occlusion = 1;
                surface.specular = _Shine;
                surface.smoothness = 0.6;
                // Glass and thin skin shine most where one looks through their edge.
                surface.emission = input.colour.rgb * (input.colour.a * input.more.x * (0.72 + 0.7 * rim)) * lerp(1, light, 0.5);
                half4 colour = UniversalFragmentBlinnPhong(data, surface);
                return half4(MixFog(clamp(colour.rgb, 0, 6), data.fogCoord), 1);
            }
            ENDHLSL
        }
        // Passes of its own: with passes borrowed by UsePass a phone throws the whole shader away and draws everything black.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes input) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(input); return TransformObjectToHClip(input.positionOS.xyz); }
            half4 Frag(float4 at : SV_POSITION) : SV_Target { return at.z; }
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
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.normal = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }
            half4 Frag(Varyings input, bool front : SV_IsFrontFace) : SV_Target { return half4(Direction(input.normal) * (front ? 1 : -1), 0); }
            ENDHLSL
        }
    }
}
