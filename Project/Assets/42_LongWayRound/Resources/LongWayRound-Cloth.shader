// Felt and patchwork. _Kind 0 is the planet, quilted from 32 patches; 1 is anything else, coloured by its points.
Shader "Hidden/Prototypes/LongWayRound-Cloth"
{
    Properties
    {
        _Kind ("0 planet, 1 things", Float) = 1
        _Flash ("Flash", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float _Kind, _Flash;
            float4 _Tint;
            float4 _LwSun, _LwUp;
            float4 _LwPatch[32], _LwCloth[32];
            float4 _LwWave; // where, age

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : COLOR; float3 local : TEXCOORD2; };

            Varyings vert (Attributes input)
            {
                Varyings o; o.world = TransformObjectToWorld(input.positionOS.xyz); o.local = input.positionOS.xyz;
                if (_Kind < 0.5 && _LwWave.w < 3)
                {
                    float far = length(o.world - _LwWave.xyz), ring = far - _LwWave.w * 9;
                    o.world += normalize(o.world) * 0.35 * exp(-ring * ring * 0.7) * exp(-_LwWave.w * 1.3);
                }
                o.positionCS = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(input.normalOS); o.color = input.color; return o;
            }

            float weave (float2 p)
            {
                float2 k = p * 75; float w = saturate(1 - max(fwidth(k.x), fwidth(k.y)) * 0.45);
                return 1 + 0.065 * sin(k.x) * sin(k.y) * w;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            // A line of a given half width, smooth at any distance
            float band (float d, float half_) { float f = max(fwidth(d), 1e-4); return saturate((half_ - abs(d)) / f + 0.5); }

            float3 patchwork (float3 p, inout float3 n)
            {
                int a = 0, b = 0; float best = -2, next = -2;
                for (int i = 0; i < 32; i++)
                {
                    float d = dot(p, _LwPatch[i].xyz);
                    if (d > best) { next = best; b = a; best = d; a = i; }
                    else if (d > next) { next = d; b = i; }
                }
                float3 s1 = _LwPatch[a].xyz, s2 = _LwPatch[b].xyz, over = normalize(s2 - s1), middle = normalize(s1 + s2);
                float far = max(0, -dot(p - middle, over) * 12);
                float3 along = normalize(cross(middle, over));
                // the patch's own flat coordinates
                float3 x = normalize(cross(s1, float3(0.31, 0.93, 0.19))), y = cross(s1, x);
                float2 q = float2(dot(p, x), dot(p, y)) * 12;
                float3 base = _LwCloth[a].rgb, pale = lerp(base, float3(1, 0.97, 0.9), 0.55), deep = base * 0.78;
                float3 c = base; int kind = (int)(_LwPatch[a].w + 0.5);
                float soft = saturate(1 - max(fwidth(q.x), fwidth(q.y)) * 1.6);
                if (kind == 1)
                {
                    float2 t = frac(q / 1.15) - 0.5;
                    float h = smoothstep(0.02, -0.02, abs(t.x) - 0.2), v = smoothstep(0.02, -0.02, abs(t.y) - 0.2);
                    c = lerp(base, deep, (h + v) * 0.55);
                    c = lerp(c, pale, (band(abs(t.x) - 0.34, 0.025) + band(abs(t.y) - 0.34, 0.025)) * 0.6 * soft);
                }
                else if (kind == 2)
                {
                    float2 g = q / 0.62; g.x += 0.5 * fmod(floor(g.y) + 64, 2);
                    float r = length(frac(g) - 0.5);
                    c = lerp(base, pale, saturate((0.2 - r) / max(fwidth(r), 1e-3) + 0.5));
                }
                else if (kind == 3)
                {
                    float t = frac(q.x / 0.7) - 0.5;
                    c = lerp(base, pale, band(t, 0.17)); c = lerp(c, deep, band(abs(t) - 0.33, 0.035) * soft);
                }
                else if (kind == 4)
                {
                    float2 g = q / 1.05, cell = floor(g), f = frac(g) - 0.5 - (float2(hash(cell), hash(cell + 7.3)) - 0.5) * 0.4;
                    float ang = atan2(f.y, f.x) + hash(cell + 3.1) * 6, r = length(f), petal = 0.17 + 0.065 * cos(ang * 5);
                    c = lerp(base, pale, saturate((petal - r) / max(fwidth(r), 1e-3) + 0.5));
                    c = lerp(c, float3(1, 0.72, 0.2), saturate((0.065 - r) / max(fwidth(r), 1e-3) + 0.5));
                }
                c *= weave(q);
                // stuffed: the cloth rolls over into the seam
                float fold = saturate(1 - far / 0.42);
                float3 toSeam = normalize(over - n * dot(over, n));
                n = normalize(n + toSeam * fold * fold * 0.85);
                c *= 1 - 0.3 * pow(saturate(1 - far / 0.12), 2);
                // running stitch on each side
                float run = dot(p, along) * 12;
                float dash = saturate((0.32 - abs(frac(run / 0.2) - 0.5)) / max(fwidth(run / 0.2), 1e-3) + 0.5);
                float3 thread = dot(base, float3(0.3, 0.6, 0.1)) > 0.72 ? base * float3(0.62, 0.45, 0.45) : float3(1, 0.97, 0.9);
                c = lerp(c, thread, band(far - 0.14, 0.022) * dash);
                return c;
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - input.world), n = normalize(input.normal);
                float3 up = normalize(input.world);
                float3 c;
                if (_Kind < 0.5) c = patchwork(up, n);
                else
                {
                    float3 l = input.local;
                    c = input.color.rgb * _Tint.rgb * weave(l.xy + l.z * float2(0.7, 0.6));
                }
                c *= c; // to linear
                float shade = 1;
                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                shade = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.world + n * 0.04));
                #endif
                float lit = saturate((dot(n, _LwSun.xyz) + 0.35) / 1.35) * lerp(0.35, 1, shade);
                float3 sky = lerp(float3(0.36, 0.27, 0.34), float3(0.5, 0.56, 0.7), saturate(dot(n, up) * 0.5 + 0.5));
                float3 light = sky + float3(1.02, 0.9, 0.74) * lit;
                float rim = pow(1 - saturate(dot(n, view)), 2.5);
                float3 o = c * light + rim * lerp(float3(0.22, 0.16, 0.14), c * 0.6 + 0.08, 0.4) * (_Kind < 0.5 ? 0.6 : 1);
                o = o * (1 + o * 0.12) / (1 + o * 0.3) * 1.08;
                return half4(lerp(o, float3(1, 0.9, 0.8), _Flash), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Back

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

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert (float4 position : POSITION) : SV_POSITION { return TransformObjectToHClip(position.xyz); }
            half4 frag () : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
