// The ways of the castle: old paving in the earth of the yard. It only makes the ground below lighter and darker, so it is lit by the same lamps and lies in the same fog without asking for either.
Shader "ProtectTheKing/Trodden"
{
    Properties { [NoScaleOffset] _Stones ("Stones", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "AlphaTest+40" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor SrcColor
            ZWrite Off
            Offset -2, -6
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Stones); SAMPLER(sampler_Stones);
            struct Attributes { float3 place : POSITION; half much : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half2 much : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.position = TransformObjectToHClip(input.place);
                o.uv = input.place.xz;
                // In the fog the ground itself is hardly seen any more: there the stones must not show either.
                o.much = half2(input.much, saturate(ComputeFogIntensity(ComputeFogFactor(o.position.z))));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half stone = SAMPLE_TEXTURE2D(_Stones, sampler_Stones, i.uv * 0.37).r;
                half wear = SAMPLE_TEXTURE2D(_Stones, sampler_Stones, i.uv.yx * 0.043).g; // broad patches, where earth lies over the stones
                half there = saturate((i.much.x * 1.5 - wear) * 3) * i.much.y;
                return half4((0.5 + (stone - 0.42) * 0.85 * there).xxx, 1);
            }
            ENDHLSL
        }
    }
}
