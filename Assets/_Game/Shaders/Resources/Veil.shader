// The fog among the treetops: looks at how far and how high the things in the upper half of the view are, and lets them fade into the ceiling of fog.
// Drawn by MistField as a dome around the camera. The open sky is left alone, FoggySky has the same fog.
Shader "ProtectTheKing/Veil"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Veil"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest Always Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "../Ceiling.hlsl"

            float _PtkRoof; // 1 under the roof of a cave: no treetops there

            struct Varyings { float4 position : SV_POSITION; };

            Varyings Vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.position = TransformWorldToHClip(_WorldSpaceCameraPos + vertex.xyz);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.position);
                float raw = SampleSceneDepth(uv);
                #if UNITY_REVERSED_Z
                if (raw <= 0.0) discard;
                #else
                if (raw >= 1.0) discard;
                raw = raw * 2.0 - 1.0;
                #endif
                float3 way = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP) - _WorldSpaceCameraPos;
                if (way.y < 4.5) discard;
                float far = length(way);
                float3 d = way / far;
                // Only the part of the way that lies in the high fog counts.
                float clouds = PtkClouds(d), thick = (1.0 - _PtkRoof) * PtkDensity() * 3.1 * far * (1.0 - 4.5 / way.y) * (0.45 + 1.1 * clouds);
                return half4(PtkCeiling(d, clouds), 1.0 - exp(-thick * thick));
            }
            ENDHLSL
        }
    }
}
