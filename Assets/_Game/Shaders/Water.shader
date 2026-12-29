// Dark night water: flowing ripples, sky reflection, moon glint, foam and a soft shore.
// Mesh data: uv = (metres across, travel along the flow), tangent = across, colour r = foam, g = flow speed, a = opacity.
Shader "ProtectTheKing/Water"
{
    Properties
    {
        _Deep ("Deep colour", Color) = (0.05, 0.09, 0.11, 1)
        _Sky ("Reflected sky", Color) = (0.24, 0.31, 0.43, 1)
        _Foam ("Foam", Color) = (0.72, 0.8, 0.86, 1)
        _Ripple ("Ripple strength", Range(0, 1)) = 0.32
        _Flow ("Flow speed", Float) = 1.2
        _Glint ("Moon glint", Float) = 3
        [Enum(Off, 0, On, 1)] _ZWrite ("Write depth", Float) = 1
    }
    SubShader
    {
        // Drawn after the solid world, so the depth texture holds the river bed and gives a soft shore.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Water"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_ZWrite]
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Deep;
                float4 _Sky;
                float4 _Foam;
                float _Ripple;
                float _Flow;
                float _Glint;
                float _ZWrite;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 acrossWS : TEXCOORD3;
                float4 color : TEXCOORD4;
                float eyeDepth : TEXCOORD5;
            };

            float PtkHash(float2 p)
            {
                float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            // Value noise with its slope: x = value, yz = derivative.
            float3 PtkNoise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                float2 u = f * f * (3.0 - 2.0 * f), du = 6.0 * f * (1.0 - f);
                float a = PtkHash(i), b = PtkHash(i + float2(1, 0)), c = PtkHash(i + float2(0, 1)), d = PtkHash(i + float2(1, 1));
                float k = a - b - c + d;
                return float3(a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y,
                              du * (float2(b - a, c - a) + k * u.yx));
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.acrossWS = TransformObjectToWorldDir(input.tangentOS.xyz);
                o.uv = input.uv;
                o.color = input.color;
                o.eyeDepth = -TransformWorldToView(o.positionWS).z;
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float travel = _Time.y * _Flow * input.color.g;
                float2 p = float2(input.uv.x, input.uv.y - travel);
                float still = _Time.y * 0.22;

                // Two layers: long waves carried by the flow, and small ones that also slide sideways.
                float3 big = PtkNoise(p * float2(0.75, 0.45) + float2(still, 0));
                float3 tiny = PtkNoise(p * float2(2.3, 1.5) + float2(-still * 1.7, still));
                float calm = saturate(1.15 - input.eyeDepth / 90.0);
                float2 slope = (big.yz * 0.55 + tiny.yz * 0.45) * _Ripple * calm;

                float3 up = normalize(input.normalWS + 1e-5);
                float3 across = normalize(input.acrossWS + 1e-5);
                float3 along = cross(across, up);
                float3 n = normalize(up - across * slope.x - along * slope.y);
                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));

                // The reflection runs from the fog at the horizon to the sky above.
                float fresnel = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float3 mirrored = reflect(-v, n);
                float3 sky = lerp(unity_FogColor.rgb * 1.3, _Sky.rgb, saturate(mirrored.y * 1.6 + 0.1));
                float3 colour = lerp(_Deep.rgb * (unity_AmbientSky.rgb * 2.0 + _MainLightColor.rgb * 0.3), sky, fresnel);

                float3 moon = _MainLightPosition.xyz;
                float glint = saturate(dot(n, normalize(moon + v)));
                colour += _MainLightColor.rgb * (pow(glint, 260.0) * _Glint + pow(glint, 36.0) * 0.07) * calm;

                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)), _ZBufferParams);
                float depth = max(behind - input.eyeDepth, 0.0);

                // Foam: streaks in fast water, plus a thin broken line along the shore.
                float foamAmount = saturate(input.color.r + saturate(1.0 - depth * 2.2) * 0.28);
                if (foamAmount > 0.01)
                {
                    float streak = PtkNoise(p * float2(2.6, 0.8) + 17.0).x * 0.6 + PtkNoise(p * float2(6.5, 2.6) + 5.0).x * 0.4;
                    float foam = smoothstep(1.0 - foamAmount, 1.35 - foamAmount, streak) * saturate(foamAmount * 2.0);
                    float3 lit = unity_AmbientSky.rgb * 1.2 + _MainLightColor.rgb * (0.12 + 0.35 * saturate(dot(n, moon)));
                    colour = lerp(colour, _Foam.rgb * lit, foam * 0.85);
                }

                colour = MixFog(colour, ComputeFogFactorZ0ToFar(input.eyeDepth));
                return half4(colour, saturate(depth * 3.5) * input.color.a);
            }
            ENDHLSL
        }
    }
}
