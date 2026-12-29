// The beam of the signal lantern in the harbour: an open cone that shines into the mist, bright at the lantern and gone at its end.
Shader "ProtectTheKing/Beam"
{
    Properties { [HDR] _Tint ("Tint", Color) = (1, 0.8, 0.5, 1) }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+28" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float along : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.along = input.uv.y;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = GetWorldSpaceViewDir(input.positionWS);
                float away = length(view);
                // Soft at its edges, and nothing where the camera stands in it.
                float body = abs(dot(normalize(input.normalWS + 1e-5), view / away));
                float left = 1 - input.along;
                float fog = exp(-away * unity_FogParams.x * 0.5);
                return half4(_Tint.rgb * (body * body * left * left * fog * saturate(away / 4)), 0);
            }
            ENDHLSL
        }
    }
}
