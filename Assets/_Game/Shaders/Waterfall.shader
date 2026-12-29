// Falling water: bright streaks racing down, ragged edges, lit by the moon and the sky.
// Mesh data: uv = (metres across, seconds since leaving the lip), uv2 = (metres from the nearer edge, seed), colour r = foam, a = opacity.
Shader "ProtectTheKing/Waterfall"
{
    Properties
    {
        _Water ("Thin water", Color) = (0.34, 0.45, 0.55, 1)
        _White ("White water", Color) = (0.86, 0.92, 0.97, 1)
        _Brightness ("Brightness", Float) = 1
        _Opacity ("Opacity", Range(0, 1)) = 0.92
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Waterfall"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Water;
                float4 _White;
                float _Brightness;
                float _Opacity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 edge : TEXCOORD1;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0; // xy = uv, zw = edge distance and seed
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float fog : TEXCOORD3;
            };

            float PtkHash(float2 p)
            {
                float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float PtkNoise(float2 p)
            {
                float2 i = floor(p), f = p - i;
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(PtkHash(i), PtkHash(i + float2(1, 0)), f.x), lerp(PtkHash(i + float2(0, 1)), PtkHash(i + float2(1, 1)), f.x), f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = float4(input.uv, input.edge);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // uv.y is already in seconds, so moving it with the clock makes the water speed up as it falls.
                float2 p = float2(input.uv.x + input.uv.w * 13.0, input.uv.y - _Time.y);
                float sway = PtkNoise(float2(p.x * 0.6, p.y * 1.5)) * 0.7;
                float broad = PtkNoise(float2(p.x * 1.6 + sway, p.y * 2.6));
                float fine = PtkNoise(float2(p.x * 6.5 + sway * 2.0, p.y * 5.5 + 9.0));
                float streak = broad * 0.55 + fine * 0.45;

                float white = saturate(smoothstep(0.32, 0.72, streak) + input.color.r * 0.55);
                float ragged = saturate((input.uv.z - (1.0 - streak) * 0.75) * 2.4);
                float gaps = lerp(smoothstep(0.12, 0.42, streak), 1.0, saturate(input.color.r));

                float facing = abs(dot(normalize(input.normalWS + 1e-5), _MainLightPosition.xyz));
                float3 lit = unity_AmbientSky.rgb * 1.5 + _MainLightColor.rgb * (0.2 + 0.3 * facing);
                float3 colour = lerp(_Water.rgb, _White.rgb, white) * lit * _Brightness;
                float alpha = input.color.a * ragged * lerp(0.4, 1.0, max(white, gaps * 0.6)) * _Opacity;
                // White water shines through the fog further than anything else, so a fall looms up as a pale shape.
                float clear = pow(max(ComputeFogIntensity(input.fog), 0.0001), 0.2);
                return half4(lerp(unity_FogColor.rgb, colour, clear), alpha * lerp(0.55, 1.0, clear));
            }
            ENDHLSL
        }
    }
}
