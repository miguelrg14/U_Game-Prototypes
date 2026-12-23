// Everything of demo 38: solid things, the sky and the clouds. Vertex alpha 0 gives its own light. Lives in Resources so it is always in player builds.
Shader "Hidden/Prototypes/LightCargo-Body"
{
    Properties
    {
        _Kind ("0 solid, 1 sky, 2 cloud", Float) = 0
        _Worn ("How spoiled", Float) = 0
        _Fire ("Burning", Float) = 0
        _Lit ("Under the mouse", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _Kind, _Worn, _Fire, _Lit;
            float4 _LcSun, _LcLamp;                 // towards the sun; the lantern of the hold and how bright
            half4 _LcSunColor, _LcHigh, _LcLow;
            float _LcNight, _LcStorm, _LcFlash, _LcTime;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; half4 color : COLOR; };

            Varyings vert (Attributes input)
            {
                Varyings o;
                o.world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                return o;
            }

            float hash (float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }

            half3 sky (float3 d)
            {
                half3 c = lerp(_LcLow.rgb, _LcHigh.rgb, smoothstep(-0.2, 0.55, d.y));
                c += _LcSunColor.rgb * pow(saturate(dot(d, normalize(float3(-0.35, 0.12, 1)))), 12) * 0.25 * (1 - _LcStorm) * (1 - _LcNight);
                return lerp(c, dot(c, 0.33) * half3(0.5, 0.55, 0.66), _LcStorm * 0.85) + _LcFlash * 0.5;
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 away = _WorldSpaceCameraPos - input.world, view = normalize(away), n = normalize(input.normal);
                if (dot(n, view) < 0) n = -n;
                if (_Kind > 0.5 && _Kind < 1.5)
                {
                    float3 d = -view, cell = floor(d * 130);
                    float h = hash(cell + 7);
                    return half4(sky(d) + _LcNight * (1 - _LcStorm) * step(0.985, h) * smoothstep(0.3, 0.05, length(frac(d * 130) - 0.5)) * saturate(d.y * 3 + 0.4) * frac(h * 913.7), 1);
                }
                half3 c;
                float lit = dot(n, _LcSun.xyz);
                if (_Kind > 1.5)
                {
                    // Clouds: soft light that goes through them, and thin at the edge
                    half3 bright = _LcSunColor.rgb * 0.75 + _LcHigh.rgb * 0.35, dark = _LcLow.rgb * 0.62 + _LcHigh.rgb * 0.3;
                    c = lerp(dark, bright, smoothstep(-0.7, 1, lit * 0.75 + n.y * 0.4));
                    c = lerp(c, dot(c, 0.33) * half3(0.42, 0.45, 0.55), _LcStorm * 0.9) + _LcFlash * 0.7;
                    c = lerp(sky(-view), c, smoothstep(0.05, 0.75, dot(n, view)));
                }
                else
                {
                    half3 albedo = input.color.rgb * input.color.rgb * (0.35 + 0.65 * input.color.rgb);
                    float shade = 1;
                    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    shade = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.world));
                    #endif
                    albedo = lerp(albedo, dot(albedo, 0.33) * half3(0.5, 0.42, 0.3), _Worn * 0.85);
                    half3 ambient = lerp(_LcLow.rgb * half3(0.42, 0.4, 0.4), _LcHigh.rgb * 0.55 + _LcLow.rgb * 0.45, n.y * 0.5 + 0.5);
                    half3 sun = _LcSunColor.rgb * (1 - 0.75 * _LcStorm);
                    c = albedo * (ambient * (1 - 0.4 * _LcStorm) + sun * saturate(lit) * shade * 1.5 + _LcFlash);
                    c += sun * pow(saturate(dot(n, normalize(view + _LcSun.xyz))), 50) * 0.18 * shade;
                    float3 to = _LcLamp.xyz - input.world;
                    c += albedo * half3(1, 0.66, 0.34) * _LcLamp.w * (0.35 + 0.65 * saturate(dot(n, normalize(to)))) * 14 / (5 + dot(to, to));
                    c += (1 - input.color.a) * input.color.rgb * input.color.rgb * (1.1 + 0.9 * _LcNight);
                    c += _Fire * half3(1, 0.32, 0.06) * (0.35 + 0.3 * sin(_LcTime * 17 + input.world.y * 9) + 0.2 * sin(_LcTime * 31 + input.world.x * 13));
                    c += _Lit * half3(0.16, 0.14, 0.08) + _Lit * pow(1 - saturate(dot(n, view)), 2) * 0.4;
                }
                c = lerp(c, sky(-view), 1 - exp(-pow(max(0, length(away) - 32) / (_Kind > 1.5 ? 95 : 60), 2)));
                return half4(c, 1);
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
