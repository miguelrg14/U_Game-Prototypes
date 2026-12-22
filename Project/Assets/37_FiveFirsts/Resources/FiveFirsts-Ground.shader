// An island, an islet and the sea, from the distance to the shore
Shader "Hidden/FiveFirsts/Ground"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "FiveFirsts.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; };
            Varyings vert (Attributes v) { Varyings o; o.at = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.at); return o; }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1130)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.7); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half4 frag (Varyings i) : SV_Target
            {
                float2 p = i.at.xz;
                float n1 = Noise(p * 0.18), n2 = Noise(p * 0.9), n3 = Noise(p * 5);
                float islet = distance(p, float2(55, 46)) - 6, d = min(length(p) - 46, islet);
                half3 light = _FfSunColor.rgb * saturate(_FfSun.y) + _FfSky.rgb, c;
                if (d < 0)
                {
                    half3 sand = lerp(half3(0.72, 0.5, 0.33), half3(0.86, 0.66, 0.44), n3);
                    half3 moss = lerp(half3(0.13, 0.3, 0.2), half3(0.32, 0.44, 0.17), saturate(n1 * 1.3 - 0.15 + (n2 - 0.5) * 0.35));
                    moss *= 0.86 + 0.28 * n3;
                    c = lerp(sand, moss, smoothstep(2.5, 4.5, -d + n2 * 2.2 + (n1 - 0.5) * 3));
                    float nest = distance(p, float2(0, -4));
                    c = lerp(half3(0.5, 0.33, 0.2) * (0.75 + 0.5 * n3), c, smoothstep(2.2, 3.2, nest + (n2 - 0.5)));
                    c *= lerp(0.72, 1, smoothstep(0, 1.1, -d + (n2 - 0.5) * 0.6)); // wet sand
                    c = c * (light + Glow(i.at));
                }
                else
                {
                    float t = _Time.y, deep = 1 - exp(-d * 0.16);
                    float2 w = p * 0.8 + float2(t * 0.5, t * 0.3);
                    float waves = Noise(w) + 0.6 * Noise(p * 1.9 - t * 0.7);
                    c = lerp(half3(0.2, 0.62, 0.58), half3(0.03, 0.17, 0.3), deep) * (0.8 + 0.25 * waves) * light;
                    float3 v = normalize(_WorldSpaceCameraPos - i.at), up = normalize(float3((Noise(w + 0.2) - Noise(w)) * 0.9, 1, (Noise(w + float2(0, 0.3)) - Noise(w)) * 0.9));
                    c = lerp(c, _FfFog.rgb, 0.55 * pow(1 - saturate(dot(up, v)), 3));
                    c += pow(saturate(dot(up, normalize(v + _FfSun.xyz))), 240) * 1.2 * _FfSunColor.rgb;
                    float foam = smoothstep(0.75, 1, sin(d * 2.1 + t * 1.1 + n1 * 5) * 0.5 + 0.5) * exp(-d * 0.45) + smoothstep(0.5, 0, d + (n2 - 0.5) * 0.5);
                    c = lerp(c, light * 0.95, saturate(foam * 0.85));
                }
                return half4(Haze(c, i.at), 1);
            }
            ENDHLSL
        }
    }
}
