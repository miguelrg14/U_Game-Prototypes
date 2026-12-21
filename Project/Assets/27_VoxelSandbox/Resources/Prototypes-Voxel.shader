// Blocks lit by the light stored in their corners: x shade, y sky, z lamps, w glows by itself. The grain is drawn from
// the position in the world, eight texels to a block, so quads of any size keep the same texture.
Shader "Hidden/Prototypes/Voxel"
{
    Properties
    {
        _Day ("Daylight", Range(0, 1)) = 1
        _Fog ("Fog colour", Color) = (0.6, 0.75, 0.95, 1)
        _FogRange ("Fog start and end", Vector) = (50, 110, 0, 0)
        _Shade ("Corner shade", Range(0, 1)) = 1
        _Src ("Source blend", Float) = 1
        _Dst ("Destination blend", Float) = 0
        _ZWrite ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend [_Src] [_Dst]
            ZWrite [_ZWrite]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Fog;
            float4 _FogRange;
            half _Day;
            half _Shade;
            float _Src;
            float _Dst;
            float _ZWrite;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 light : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float4 light : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings vert (Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = input.normalOS;
                output.color = input.color;
                output.light = input.light;
                return output;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 n = input.normalWS;
                // A hair inside the block, or both sides of a face would fight over the grain
                float3 texel = floor((input.positionWS - n * 0.02) * 8.0);
                half grain = lerp(0.86, 1.08, Hash(texel));
                half3 albedo = pow(abs(input.color.rgb), 2.2) * grain;
                // Fixed faces: brightest on top, darkest below, x and z told apart
                half face = n.y > 0.5 ? 1.0 : n.y < -0.5 ? 0.55 : abs(n.x) > 0.5 ? 0.72 : 0.84;
                half shade = lerp(1.0, lerp(0.42, 1.0, input.light.x), _Shade);
                half3 sun = lerp(half3(0.05, 0.07, 0.16), half3(1.0, 0.97, 0.9), _Day) * pow(saturate(input.light.y), 1.7);
                half3 lamps = half3(1.0, 0.72, 0.38) * pow(saturate(input.light.z), 1.8) * 1.15;
                half3 lit = albedo * face * shade * (max(sun, lamps) + 0.25 * min(sun, lamps) + 0.012);
                lit = lerp(lit, albedo * 1.35, input.light.w);
                float d = distance(input.positionWS, GetCameraPositionWS());
                half fog = saturate((d - _FogRange.x) / (_FogRange.y - _FogRange.x));
                return half4(lerp(lit, _Fog.rgb, fog * fog), input.color.a);
            }
            ENDHLSL
        }
    }
}
