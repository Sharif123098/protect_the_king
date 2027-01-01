// The signposts and boards of the castle: wood with painted letters. All of them are one mesh of one look.
// Their little lantern is painted in by the builder (uv2.x), so that none of them needs a lamp of its own.
Shader "ProtectTheKing/Sign"
{
    Properties
    {
        [NoScaleOffset] _Letters ("Letters", 2D) = "black" {}
        [NoScaleOffset] _GrainMap ("Stuffs", 2DArray) = "" {}
        _Lantern ("Light of the lanterns", Color) = (1, 0.7, 0.38, 1)
        _Paint ("Colour of the letters", Color) = (0.84, 0.76, 0.56, 1)
        _Burns ("How brightly they burn now", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Letters); SAMPLER(sampler_Letters);
            TEXTURE2D_ARRAY(_GrainMap); SAMPLER(sampler_GrainMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _Lantern, _Paint;
                half _Burns;
            CBUFFER_END
            // colour a: 1 for a flame, which shines by itself. uv: letter, and where on its wood. more: light of the lantern, which stuff.
            struct Attributes { float3 place : POSITION; float3 normal : NORMAL; half4 colour : COLOR; float4 uv : TEXCOORD0; float2 more : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; float4 uv : TEXCOORD0; half4 colour : TEXCOORD1; half3 light : TEXCOORD2; half2 more : TEXCOORD3; }; // colour a: fog

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.position = TransformObjectToHClip(input.place);
                half3 normal = TransformObjectToWorldNormal(input.normal);
                o.light = max(0, SampleSH(normal)) + _Lantern.rgb * (input.more.x * _Burns) + input.colour.a * _Burns * 1.5;
                o.uv = input.uv;
                o.colour = half4(input.colour.rgb, ComputeFogFactor(o.position.z));
                o.more = half2(input.more.y, input.colour.a);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half grain = SAMPLE_TEXTURE2D_ARRAY(_GrainMap, sampler_GrainMap, i.uv.zw, i.more.x).b * 2 - 1;
                half paint = SAMPLE_TEXTURE2D(_Letters, sampler_Letters, i.uv.xy).a;
                half3 wood = i.colour.rgb * (1 + grain * 0.75 * (1 - i.more.y));
                half3 colour = lerp(wood, _Paint.rgb * (1 + grain * 0.3), paint * 0.95) * i.light;
                return half4(MixFog(colour, i.colour.a), 1);
            }
            ENDHLSL
        }
        Pass // what the fog in the treetops and the glow of the lamps ask for
        {
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float3 place : POSITION) : SV_POSITION { return TransformObjectToHClip(place); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
