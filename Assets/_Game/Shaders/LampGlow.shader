// The glow a lamp throws into the fog around it: one soft additive card per lamp, all drawn in one batch.
// The object's matrix carries: first column x = radius in metres, second y = strength, third = colour (see NightLights).
Shader "ProtectTheKing/Lamp Glow"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Clear ("Fades with distance in clear air", Float) = 0.0126
        _Thick ("Fades with distance times fog density", Float) = 0.42
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+30" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Clear;
                float _Thick;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 data : TEXCOORD1; half3 colour : TEXCOORD2; }; // strength, eye depth of the lamp, radius

            Varyings Vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float4x4 m = GetObjectToWorldMatrix();
                float radius = m._m00, strength = m._m11;
                float3 view = TransformWorldToView(float3(m._m03, m._m13, m._m23));
                float away = length(view);
                // Almost gone while the camera stands inside the glow, and for lamps behind it.
                strength *= exp(-away * (_Clear + _Thick * unity_FogParams.x * 0.8326)) * lerp(0.015, 1.0, smoothstep(0.35, 1.6, away / radius)) * smoothstep(0.35, -0.35, view.z / radius);
                float2 corner = input.uv * 2.0 - 1.0;
                // Kept in front of the near plane, so the glow does not vanish next to a lamp.
                float3 place = view;
                place.z = min(place.z, -0.3);
                if (view.z > radius || strength < 0.003) corner = 0.0;
                place.xy += corner * radius;
                o.positionCS = mul(UNITY_MATRIX_P, float4(place, 1.0));
                o.uv = corner;
                o.data = float3(strength, -view.z, radius);
                o.colour = _Tint.rgb * float3(m._m02, m._m12, m._m22);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float r = saturate(1.0 - length(input.uv));
                float glow = r * r * r * (0.35 + 0.65 * r * r) + pow(r, 16.0) * 0.9;
                // Only the part of the glow in front of whatever stands there is seen.
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                float open = smoothstep(-0.55, 0.45, (behind - input.data.y) / input.data.z);
                return half4(input.colour * (glow * open * input.data.x), 0);
            }
            ENDHLSL
        }
    }
}
