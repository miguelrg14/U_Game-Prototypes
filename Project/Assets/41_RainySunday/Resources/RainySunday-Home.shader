// Everything in the flat. The light of the windows and of the lamps comes from a small map of the floor; the candles are
// points of light whose shadows are found by walking over a map of how far the walls are.
Shader "Hidden/Prototypes/RainySunday-Home"
{
    Properties
    {
        _Mark ("Mark over all", Color) = (0, 0, 0, 0)
        _Clear ("Glass", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Src ("Source", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination", Float) = 0
        _Write ("Depth", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            Blend [_Src] [_Dst]
            ZWrite [_Write]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _Mark;
            float _Clear, _Src, _Dst, _Write;
            CBUFFER_END
            TEXTURE2D(_RsLight); SAMPLER(sampler_RsLight);
            TEXTURE2D(_RsNear); SAMPLER(sampler_RsNear);
            float4 _RsFlame[6], _RsWall[6];
            float4 _RsSky, _RsLamp, _RsAmbient;
            float _RsTime;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 kind : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; nointerpolation float kind : TEXCOORD2; half4 color : COLOR; };

            Varyings vert (Attributes input)
            {
                Varyings o;
                o.world = TransformObjectToWorld(input.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(input.normalOS);
                o.kind = input.kind.x; o.color = input.color;
                return o;
            }

            float Hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            float Joint (float x, float wide) { float f = abs(frac(x) - 0.5); float w = fwidth(x); return smoothstep(0.5 - wide - w, 0.5 - wide + w, f); }

            int RoomOf (float2 p)
            {
                if (p.y < 4.4) return p.x < 6.4 ? 0 : 1;
                if (p.y < 5.6) return 2;
                return p.x < 4.4 ? 3 : p.x < 8.2 ? 4 : 5;
            }

            static const float2 Lamp[6] = { float2(3.2, 2.2), float2(8.7, 2.2), float2(6.4, 5), float2(2.2, 7.3), float2(6.3, 7.1), float2(9.5, 7.3) };

            half3 Finish (half3 c) { return c / (1 + max(max(c.r, c.g), c.b) * 0.26) * 1.12; }

            half4 frag (Varyings input) : SV_Target
            {
                int kind = (int)round(input.kind);
                float3 p = input.world, n = normalize(input.normal), look = normalize(_WorldSpaceCameraPos - p);
                if (dot(n, look) < -0.2) n = -n;
                half3 c = input.color.rgb;
                float shine = 0, wrap = 0.25, own = 0;
                int room = RoomOf(p.xz + n.xz * 0.1);
                float side = abs(n.x) > abs(n.z) ? p.z : p.x;
                if (kind == 1)
                {
                    c = _RsWall[room].rgb;
                    if (room == 5) { float2 q = float2(side, p.y) / 0.2; c = lerp(c * (0.94 + 0.09 * Hash(floor(q))), c * 0.7, max(Joint(q.x, 0.025), Joint(q.y, 0.025))); shine = 0.35; if (p.y > 1.7) { c = half3(0.62, 0.72, 0.72); shine = 0; } }
                    else
                    {
                        c *= 0.96 + 0.08 * Noise(float2(side, p.y) * 7);
                        if (room == 3) { float2 q = float2(side, p.y) / 0.34; q.x += 0.5 * fmod(floor(q.y), 2); float2 f = frac(q) - 0.5; c = lerp(c, c * 1.35 + 0.05, smoothstep(0.13, 0.1, length(f))); }
                        if (room == 0) c *= 1 + 0.07 * step(0.5, frac(side / 0.24));
                        if (room == 2 && p.y < 0.95) c = half3(0.36, 0.5, 0.48) * (1 - 0.25 * Joint(side / 0.16, 0.03));
                    }
                }
                else if (kind == 2)
                {
                    float row = floor(p.z / 0.16), x = p.x / 1.1 + row * 0.37;
                    c *= (0.8 + 0.36 * Hash(float2(floor(x), row))) * (0.94 + 0.12 * Noise(float2(p.x * 2.5, p.z * 45)));
                    c *= 1 - 0.45 * max(Joint(x, 0.003), Joint(p.z / 0.16, 0.02)); shine = 0.18;
                }
                else if (kind == 3) { float2 q = p.xz / 0.32; float k = fmod(floor(q.x) + floor(q.y), 2); c = lerp(c, half3(0.44, 0.19, 0.12), abs(k)); c *= 1 - 0.3 * max(Joint(q.x, 0.015), Joint(q.y, 0.015)); shine = 0.25; }
                else if (kind == 4) { float2 q = p.xz / 0.25; c *= 0.92 + 0.14 * Hash(floor(q)); c *= 1 - 0.3 * max(Joint(q.x, 0.02), Joint(q.y, 0.02)); shine = 0.4; }
                else if (kind == 5) { wrap = 0.75; shine = 0.06; }
                else if (kind == 6) { c *= 0.93 + 0.14 * Noise(float2(side + p.z, p.y) * 130); wrap = 0.5; }
                else if (kind == 7) { c *= 0.88 + 0.24 * Noise(float2((p.x + p.z) * 3, p.y * 55 + (p.x - p.z) * 12)); shine = 0.12; }
                else if (kind == 8) shine = 0.8;
                else if (kind == 9) own = 1;
                else if (kind == 11) shine = 0.55;
                else if (kind == 12) { c *= 0.82 + 0.3 * Noise(p.xz * 60); wrap = 0.4; }

                // The faces of children are never in the dark side of anything
                float2 uv = (p.xz + n.xz * 0.14) / float2(11, 9);
                float4 map = SAMPLE_TEXTURE2D_LOD(_RsLight, sampler_RsLight, uv, 0);
                float up = n.y * 0.5 + 0.5;
                // Soft shade where walls meet each other, the floor and the ceiling
                float wall = SAMPLE_TEXTURE2D_LOD(_RsNear, sampler_RsNear, (p.xz + n.xz * 0.17) / float2(11, 9), 0).r;
                float corner = lerp(0.62, 1, saturate(wall / 0.45));
                if (abs(n.y) < 0.5) corner = lerp(corner, 1, 0.3) * lerp(0.72, 1, saturate(p.y / 0.5)) * lerp(0.85, 1, saturate((2.6 - p.y) / 0.4));
                if (kind == 5 || kind == 6 || kind == 11) corner = lerp(corner, 1, 0.7);

                half3 light = _RsAmbient.rgb * (0.75 + 0.35 * up + 0.1 * n.z) * corner;
                float2 way = map.ba;
                light += _RsSky.rgb * map.r * (0.62 + 0.55 * saturate(dot(n.xz, way) + n.y * 0.4)) * corner;
                float3 toLamp = float3(Lamp[room].x, 2.1, Lamp[room].y) - p;
                float3 l = normalize(toLamp);
                float nl = saturate((dot(n, l) + wrap) / (1 + wrap));
                float lamp = map.g * _RsLamp.a;
                light += _RsLamp.rgb * lamp * (0.3 + 0.75 * nl) * corner;
                half3 gloss = shine * pow(saturate(dot(n, normalize(l + look))), 60) * lamp * _RsLamp.rgb;

                for (int i = 0; i < 6; i++)
                {
                    float4 f = _RsFlame[i];
                    if (f.w <= 0) continue;
                    float3 d = f.xyz - p; float dist = length(d);
                    if (dist > 5) continue;
                    d /= max(dist, 0.001);
                    float facing = saturate((dot(n, d) + wrap + 0.1) / (1.1 + wrap));
                    float fall = f.w / (1 + 2.2 * dist * dist) * saturate((5 - dist) / 1.5);
                    if (facing * fall < 0.004) continue;
                    float seen = 1;
                    float2 from = p.xz + n.xz * 0.12, step_ = (f.xz - from) / 11.0;
                    [unroll] for (int s = 1; s <= 10; s++) seen = min(seen, saturate((SAMPLE_TEXTURE2D_LOD(_RsNear, sampler_RsNear, (from + step_ * s) / float2(11, 9), 0).r - 0.03) * 9));
                    half3 warm = half3(1, 0.5, 0.16);
                    light += warm * facing * fall * seen * 3.1;
                    gloss += shine * warm * pow(saturate(dot(n, normalize(d + look))), 50) * fall * seen * 2;
                }
                // A highlight from the window for the things that shine
                if (shine > 0) gloss += shine * pow(saturate(dot(n, normalize(look + float3(way.x, 0.7, way.y)))), 70) * _RsSky.rgb * 0.6;
                half3 col = c * light + gloss;
                if (kind == 5) col += c * half3(0.09, 0.025, 0.012) * (1 - saturate(dot(n, look))) * (_RsLamp.a + 0.3);
                if (kind == 5 || kind == 6) col += pow(1 - saturate(dot(n, look)), 3) * (_RsSky.rgb * 0.09 + _RsLamp.rgb * _RsLamp.a * 0.04);
                // Eyes keep a spark of their own whatever the light
                if (own > 0) col = c * 1.25;
                col = lerp(col, _Mark.rgb, _Mark.a);
                col = Finish(col);
                if (_Clear > 0.5)
                {
                    float rim = pow(1 - saturate(abs(dot(n, look))), 2);
                    return half4(col * 0.7 + rim * (_RsSky.rgb * 0.5 + _RsLamp.rgb * _RsLamp.a * 0.25 + 0.06), saturate(0.16 + rim * 0.65));
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
