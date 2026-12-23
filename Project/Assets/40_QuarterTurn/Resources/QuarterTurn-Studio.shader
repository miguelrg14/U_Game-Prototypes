// The cube in a photographer's studio: lamps are shapes in the direction of what is reflected. Lives in Resources so it is always in player builds.
Shader "Hidden/Prototypes/QuarterTurn-Studio"
{
    Properties
    {
        _Kind ("0 plastic, 1 tile, 2 mirror tile, 3 ground", Float) = 0
        _Ink ("Colour", Color) = (0.02, 0.02, 0.022, 1)
        _Glow ("Lit", Float) = 0
        _Z ("Writes depth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite [_Z]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _Kind, _Glow, _QtHigh;
            half4 _Ink;
            float4 _QtSun;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            Varyings vert (Attributes input)
            {
                Varyings o; o.world = TransformObjectToWorld(input.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(input.normalOS); return o;
            }

            // A square lamp far away: 1 inside, soft at the edge
            float lamp (float3 d, float3 at, float2 size, float soft)
            {
                float3 z = normalize(at), x = normalize(cross(float3(0, 1, 0.01), z)), y = cross(z, x); float w = dot(d, z); float2 p = abs(float2(dot(d, x), dot(d, y)) / max(w, 1e-3)) - size;
                return w > 0 ? smoothstep(soft, -soft, max(p.x, p.y)) : 0;
            }

            half3 studio (float3 d, float soft)
            {
                half3 c = lerp(half3(0.035, 0.034, 0.04), half3(0.13, 0.15, 0.2), smoothstep(-0.5, 0.9, d.y));
                c += half3(1.5, 1.42, 1.3) * lamp(d, float3(-0.5, 1.25, -0.55), float2(0.55, 0.4), soft);
                c += half3(0.75, 0.95, 1.3) * lamp(d, float3(1.3, 0.25, -0.35), float2(0.16, 0.7), soft) + half3(1.2, 0.8, 0.5) * 0.7 * lamp(d, float3(-1.2, 0.1, 0.7), float2(0.14, 0.6), soft);
                return c + half3(0.8, 0.85, 1) * 0.8 * lamp(d, float3(0.35, 0.5, 1.2), float2(0.7, 0.12), soft);
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - input.world), n = normalize(input.normal); if (dot(n, view) < 0) n = -n;
                if (_Kind > 2.5) { float r = length(input.world.xz); return half4(0, 0, 0, (0.62 * exp(-r * r / 3.2) + 0.2 * exp(-r * r / 14)) * smoothstep(-0.02, 0.25, view.y)); }
                float shade = 1;
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                shade = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.world));
                #endif
                float face = saturate(dot(n, view)), rim = 0.04 + 0.96 * pow(1 - face, 5); half3 ink = _Ink.rgb * _Ink.rgb;
                half3 around = lerp(half3(0.3, 0.27, 0.27), half3(0.62, 0.68, 0.8), n.y * 0.5 + 0.5) + half3(0.1, 0.12, 0.16) * saturate(n.x);
                half3 c = ink * (around + half3(1.0, 0.95, 0.86) * saturate(dot(n, _QtSun.xyz)) * lerp(0.25, 1, shade));
                c += studio(reflect(-view, n), _Kind < 0.5 ? 0.3 : 0.07) * rim * (_Kind < 0.5 ? 1.1 : 1.6) * lerp(0.45, 1, shade) + ink * _Glow;
                c = c * (1 + c * 0.12) / (1 + c * 0.35) * 1.15;
                return half4(c, _Kind > 1.5 ? _Ink.a : 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            float4 vert (float4 position : POSITION, float3 normal : NORMAL) : SV_POSITION
            {
                float4 clip = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(position.xyz), TransformObjectToWorldNormal(normal), _LightDirection));
                #if UNITY_REVERSED_Z
                clip.z = min(clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z = max(clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }

            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
