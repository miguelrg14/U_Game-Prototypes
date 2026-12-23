// Everything in the plot. The light of the lamps, the roof overhead and the shade in the corners come from a small map
// of the plot that is worked out when a wall or a lamp moves. The sun comes in through the windows by its own shadow map.
Shader "Hidden/Prototypes/HomeMade"
{
    Properties
    {
        _Tint ("Cloth", Color) = (1, 1, 1, 1)
        _Mark ("Mark over all", Color) = (0, 0, 0, 0)
        _On ("Screen on", Float) = 0
        _Clear ("Glass", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 0
        _Write ("Depth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
        half4 _Tint, _Mark;
        float _On, _Clear, _Src, _Dst, _Write;
        CBUFFER_END
        float4 _HomeSun; // towards it, and how much
        half4 _HomeSunColor, _HomeSky, _HomeFog, _HomeLamp;
        float4 _HomeShow; // lines of the grid, footsteps, time
        TEXTURE2D(_HomeMap); SAMPLER(sampler_HomeMap);

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 kind : TEXCOORD0; };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float3 positionOS : TEXCOORD2;
            nointerpolation float kind : TEXCOORD3;
            half4 color : COLOR;
        };

        Varyings vert (Attributes input)
        {
            Varyings output;
            float3 p = input.positionOS.xyz;
            if (input.kind.x > 15.5 && input.kind.x < 16.5) p.x += sin(_HomeShow.z * 9 + p.y * 9 + p.x * 40) * 0.05 * saturate((p.y - 0.17) * 3);
            output.positionWS = TransformObjectToWorld(p);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS = TransformObjectToWorldNormal(input.normalOS);
            output.positionOS = p; output.kind = input.kind.x; output.color = input.color;
            return output;
        }

        float Hash(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
        float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
        // Lines that fade before they are thinner than a pixel
        float Joint(float x, float width) { float w = fwidth(x), e = abs(frac(x + 0.5) - 0.5); return (1 - smoothstep(width, width + max(w, 0.002), e)) * saturate(width * 2.5 / max(w, 0.001)); }

        half3 Paint(int kind, half3 c, float3 p, float3 own, float3 n, inout float shine)
        {
            float side = abs(n.x) > abs(n.z) ? p.z : p.x;
            if (kind == 1 || kind == 17)
            {
                float2 q = p.xz; float wide = 0.16, longer = 1.4;
                if (kind == 17) { float2 b = floor(p.xz / 0.5); if (fmod(abs(b.x + b.y), 2) > 0.5) q = q.yx; wide = 0.125; longer = 0.5; }
                float row = floor(q.y / wide), x = q.x / longer + (kind == 1 ? Hash(float2(row, 3)) * 7 : 0), t = Hash(float2(row, floor(x)));
                c *= (0.86 + 0.24 * t) * (0.94 + 0.12 * Noise(float2(q.x * 5 + t * 40, q.y * 55))); c *= 1 - 0.42 * max(Joint(q.y / wide, 0.02), Joint(x, 0.004)); shine = 0.25;
            }
            else if (kind == 2) { float2 q = p.xz / 0.5; if (fmod(abs(floor(q.x) + floor(q.y)), 2) > 0.5) c *= half3(0.32, 0.4, 0.42); c *= 1 - 0.2 * max(Joint(q.x, 0.012), Joint(q.y, 0.012)); shine = 0.4; }
            else if (kind == 3) { float2 q = p.xz / 0.25; c *= 0.9 + 0.16 * Hash(floor(q)); c = lerp(c, half3(0.9, 0.9, 0.88), 0.6 * max(Joint(q.x, 0.03), Joint(q.y, 0.03))); shine = 0.4; }
            else if (kind == 4 || kind == 20) c *= 0.9 + 0.2 * Noise(own.xz * 70 + own.y * 55);
            else if (kind == 6) { float g = Noise(p.xz * 0.5) * 0.55 + Noise(p.xz * 2.7) * 0.45; c *= (0.8 + 0.36 * g) * (0.9 + 0.2 * Noise(p.xz * 26 + p.y * 19)); }
            else if (kind == 7) { float row = floor(p.z / 0.5), x = p.x / 0.5 + row * 0.5; c *= 0.86 + 0.24 * Hash(float2(floor(x), row)); c *= 1 - 0.3 * max(Joint(x, 0.02), Joint(p.z / 0.5, 0.02)); }
            else if (kind == 8) { c *= 0.9 + 0.2 * Noise(float2(own.x + own.z, own.y) * float2(4, 38)); shine = 0.12; }
            else if (kind == 11) c = lerp(c, c * 0.8 + 0.2, step(0.5, frac(side / 0.25)));
            else if (kind == 12) { float row = floor(p.y / 0.12), x = side / 0.32 + row * 0.5; c *= 0.8 + 0.36 * Hash(float2(floor(x), row)); c = lerp(c, half3(0.72, 0.66, 0.58), 0.75 * max(Joint(x, 0.02), Joint(p.y / 0.12, 0.05))); }
            else if (kind == 13) { if (p.y < 1.5) { float2 q = float2(side, p.y) / 0.2; c = lerp(c * (0.93 + 0.1 * Hash(floor(q))), c * 0.72, max(Joint(q.x, 0.025), Joint(q.y, 0.025))); shine = 0.3; } else c = half3(0.86, 0.87, 0.83); }
            else if (kind == 14) { if (p.y < 1.05) { c *= 0.92 + 0.14 * Noise(float2(side * 30, p.y * 3)); c *= 1 - 0.35 * max(Joint(side / 0.2, 0.02), Joint(p.y / 1.05, 0.02)); } else c = half3(0.83, 0.77, 0.62); }
            else if (kind == 19) { float along = abs(n.x) > abs(n.z) ? p.z : p.x, row = p.y / 0.17, x = along / 0.26 + floor(row) * 0.5; c *= (0.8 + 0.34 * Hash(float2(floor(x), floor(row)))) * (0.7 + 0.42 * frac(row)); }
            return c;
        }

        half3 Finish(half3 c) { return c / (1 + max(max(c.r, c.g), c.b) * 0.26) * 1.12; }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Blend [_Src] [_Dst]
            ZWrite [_Write]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 frag (Varyings input) : SV_Target
            {
                int kind = (int)round(input.kind);
                float3 p = input.positionWS, n = normalize(input.normalWS), look = normalize(_WorldSpaceCameraPos - p);
                // Marks for what is about to be built give their own light
                if (_Clear > 1.5) return _Mark;
                if (_Clear > 0.5)
                {
                    float f = 0.08 + 0.92 * pow(1 - saturate(abs(dot(n, look))), 4);
                    return half4(Finish(_HomeSky.rgb * 1.5 + input.color.rgb * 0.12 + _HomeLamp.rgb * 0.15), saturate(f) * 0.7 + 0.12);
                }
                half4 map = SAMPLE_TEXTURE2D(_HomeMap, sampler_HomeMap, (p.xz + n.xz * 0.16 + float2(11, 9)) / float2(22, 18));
                float sun = saturate(dot(n, _HomeSun.xyz)), shine = 0, in_ = map.g * step(p.y, 2.6);
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                if (sun > 0) sun *= MainLightRealtimeShadow(TransformWorldToShadowCoord(p + n * 0.02));
                #endif
                half3 c = input.color.rgb;
                if (kind == 20) c *= _Tint.rgb;
                c = Paint(kind, c, p, input.positionOS, n, shine);
                float shade = lerp(map.b, 1, saturate(p.y * 0.9) * 0.75);
                half3 bounced = lerp(half3(0.42, 0.34, 0.27), half3(1, 1, 1), n.y * 0.5 + 0.5) * _HomeSky.rgb * (0.9 + 0.08 * n.x - 0.1 * n.z);
                half3 light = _HomeSunColor.rgb * sun * _HomeSun.w + bounced * shade * lerp(1, 0.92, in_);
                // Lamps: from about two metres up in the middle of what they light
                light += _HomeLamp.rgb * map.r * 2 * shade * (0.72 + 0.28 * abs(n.y)) * lerp(0.55, 1, in_);
                if (kind == 5) light = 0.5 + _HomeLamp.rgb * 2.4;
                if (kind == 16) light = half3(3.2, 1.7, 0.7) * (0.85 + 0.25 * sin(_HomeShow.z * 13 + p.x * 9));
                if (kind == 10) { float2 q = floor(input.positionOS.xy * 9); half3 film = 0.5 + 0.5 * cos(float3(0, 2, 4) + _HomeShow.z * 0.7 + Hash(q + floor(_HomeShow.z * 1.5)) * 2.2); c = lerp(half3(0.03, 0.035, 0.05), film * 0.8 + 0.1, _On); light = lerp(light, 1.6, _On); shine = 0.5; }
                if (kind == 18) light = 0.8;
                half3 gloss = 0;
                if (shine > 0) gloss = _HomeSunColor.rgb * _HomeSun.w * sun * pow(saturate(dot(n, normalize(look + _HomeSun.xyz))), 50) * shine * 2;
                if (kind == 15) gloss += pow(saturate(Noise(p.xz * 6 + _HomeShow.z * 0.6)), 6) * 0.6;
                c = c * light + gloss;
                if (n.y > 0.9 && p.y < 0.05)
                {
                    float2 q = p.xz; float inPlot = step(abs(q.x), 9.01) * step(abs(q.y), 7.01);
                    c = lerp(c, half3(1, 1, 1), _HomeShow.x * 0.28 * inPlot * max(Joint(q.x, 0.012), Joint(q.y, 0.012)));
                    // Footsteps: from nothing through yellow to red
                    half3 worn = lerp(half3(1, 0.85, 0.25), half3(1, 0.16, 0.1), smoothstep(0.35, 0.95, map.a));
                    c = lerp(c, worn, _HomeShow.y * inPlot * smoothstep(0.02, 0.5, map.a) * 0.8);
                }
                c = lerp(c, _Mark.rgb, _Mark.a);
                c = lerp(c, _HomeFog.rgb, smoothstep(20, 62, length(p.xz)));
                return half4(Finish(c), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex shadow
            #pragma fragment none
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;

            float4 shadow (Attributes input) : SV_POSITION
            {
                float3 p = TransformObjectToWorld(input.positionOS.xyz), n = TransformObjectToWorldNormal(input.normalOS);
                float4 clip = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
                #if UNITY_REVERSED_Z
                clip.z = min(clip.z, UNITY_NEAR_CLIP_VALUE);
                #else
                clip.z = max(clip.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return clip;
            }

            half4 none () : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            // Pictures for the catalogue
            Name "Icon"
            Tags { "LightMode" = "HomeIcon" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment icon

            half4 icon (Varyings input) : SV_Target
            {
                int kind = (int)round(input.kind); float3 n = normalize(input.normalWS); float shine = 0; half3 c = input.color.rgb;
                if (kind == 20) c *= _Tint.rgb; if (kind == 10) c = half3(0.12, 0.3, 0.5);
                c = Paint(kind, c, input.positionWS, input.positionOS, n, shine);
                float l = 0.45 + 0.2 * n.y + 0.75 * saturate(dot(n, normalize(float3(-0.45, 0.75, -0.5)))); if (kind == 5 || kind == 16) l = 1.3;
                c = Finish(c * l);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = pow(saturate(c), 1.0);
                #endif
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
