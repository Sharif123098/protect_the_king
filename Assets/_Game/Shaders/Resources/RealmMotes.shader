// What floats in the air of a realm: embers, spores, dust of crystals. One mesh of small cards around the eye, moved here alone, so it costs the processor nothing.
// A corner's position is its card's place in the box (0 to 1), uv the corner, uv2 = own time and size.
Shader "ProtectTheKing/Realm Motes"
{
    Properties
    {
        [HDR] _Tint ("Colour", Color) = (1, 1, 1, 1)
        _Size ("Size in metres", Float) = 0.02
        _Rise ("Metres it rises in a second", Float) = 0.1
        _Share ("How many are seen", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+20" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Size, _Rise, _Share;
            CBUFFER_END
            struct Attributes { float3 place : POSITION; float2 uv : TEXCOORD0; float2 own : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 colour : TEXCOORD1; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                const float3 box = float3(22, 9, 22);
                float t = _Time.y, phase = input.own.x * 40.0;
                float3 at = input.place * box + float3(sin(t * 0.31 + phase) * 0.9 + t * 0.22, t * _Rise * (0.6 + 0.8 * input.own.x) + 0.2 * sin(t * 0.8 + phase), cos(t * 0.27 + phase * 1.7) * 0.9);
                // Wraps round the eye, so it is always the same few cards.
                float3 off = frac((at - _WorldSpaceCameraPos) / box) * box - box * 0.5;
                float away = length(off);
                float seen = smoothstep(0.5, 1.6, away) * (1 - smoothstep(6.5, 10.5, away)) * (1 - smoothstep(3.0, 4.4, abs(off.y))) * saturate((_Share * 1.1 - input.own.x) * 9);
                float3 view = mul((float3x3)UNITY_MATRIX_V, off);
                view.xy += (input.uv * 2 - 1) * (_Size * (0.6 + input.own.y) * (1 + away * 0.05) * step(0.001, seen));
                o.positionCS = mul(UNITY_MATRIX_P, float4(view, 1));
                o.uv = input.uv * 2 - 1;
                o.colour = _Tint.rgb * (seen * (0.55 + 0.45 * sin(t * (1.1 + input.own.y * 2.3) + phase)));
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half r = saturate(1 - dot(input.uv, input.uv));
                return half4(input.colour * (r * r), 0);
            }
            ENDHLSL
        }
    }
}
