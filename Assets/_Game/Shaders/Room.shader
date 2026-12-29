// The inside of a room: the light of its lamps is painted into the corners of the mesh when it is built, so a whole room costs one draw and no lamp.
// Colour of a corner: rgb = root of a quarter of the light, a = how much of it flickers. uv.zw: how far a corner breathes, and its time (a second uv would not do: without one the first is read in its place).
Shader "ProtectTheKing/Room"
{
    Properties
    {
        [MainTexture] _BaseMap ("Palette", 2D) = "white" {}
        _GrainMap ("Stuffs", 2DArray) = "" {}
        _Strength ("Light", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #include "Room.hlsl"
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            half4 Frag(Varyings input) : SV_Target
            {
                half3 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * input.light.rgb;
                // The painted light has no direction, so threads and grooves only grow lighter and darker.
                Grained g = Weave(input.at.xy, input.at.z);
                colour *= g.light * (1 + clamp((g.lean.x + g.lean.y) * 0.45, -0.5, 0.6)) * (1 + g.shine * 0.25);
                return half4(MixFog(colour, input.light.a), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #include "Room.hlsl"
            #pragma vertex Vert
            #pragma fragment Depth
            half4 Depth(Varyings input) : SV_Target { return input.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #define ROOM_NORMALS
            #include "Room.hlsl"
            #pragma vertex Vert
            #pragma fragment Flat
            half4 Flat(Varyings input) : SV_Target { return half4(normalize(cross(ddy(input.world), ddx(input.world))), 0); }
            ENDHLSL
        }
    }
}
