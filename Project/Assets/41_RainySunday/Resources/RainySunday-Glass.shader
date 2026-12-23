// The window panes: the street outside, drawn from the direction of the eye, the rain on the glass, and the mist
// on the inside, where a finger leaves a clear line.
Shader "Hidden/Prototypes/RainySunday-Glass"
{
    Properties
    {
        _Mist ("Mist", 2D) = "white" {}
        _Area ("Drawing pane: centre x, centre y, size, on", Vector) = (0, 0, 1, 0)
        _Pane ("Rain and mist", Float) = 1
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Area;
            float _Pane;
            CBUFFER_END
            TEXTURE2D(_Mist); SAMPLER(sampler_Mist);
            float _RsTime, _RsDay;
            float4 _RsLamp;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; };

            Varyings vert (Attributes input)
            {
                Varyings o; o.world = TransformObjectToWorld(input.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.world); return o;
            }

            float Hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            half3 Street (float3 d)
            {
                float a = atan2(d.x, d.z), e = d.y / max(0.2, length(d.xz));
                half3 c = lerp(half3(0.3, 0.37, 0.46), half3(0.11, 0.16, 0.27), saturate(e * 1.6 + 0.1));
                c += 0.035 * sin(a * 3.1 + e * 9 + _RsTime * 0.05) * sin(a * 7.3 - e * 4);
                // Three rows of houses, the near ones darker
                for (int r = 0; r < 3; r++)
                {
                    float wide = 0.34 - r * 0.07, x = a / wide + r * 0.37, cell = floor(x), h = Hash(float2(cell, r));
                    float top = 0.2 - r * 0.1 + h * 0.14, f = frac(x) - 0.5;
                    float roof = top + (Hash(float2(cell, r + 7)) > 0.45 ? (0.5 - abs(f)) * 0.14 : 0);
                    if (e < roof)
                    {
                        c = lerp(half3(0.16, 0.2, 0.28), half3(0.07, 0.08, 0.12), r * 0.5) * (0.85 + 0.35 * Hash(float2(cell, 3)));
                        float2 w = float2(frac(x) * 3, (e - top) / 0.075); float2 id = floor(w); float2 q = frac(w);
                        float inside = step(0.22, q.x) * step(q.x, 0.78) * step(0.25, q.y) * step(q.y, 0.78) * step(w.y, -0.3);
                        float lit = step(0.72, Hash(id + cell * 7 + r * 31)) * _RsDay;
                        c = lerp(c, lerp(half3(0.04, 0.05, 0.08), half3(1.1, 0.72, 0.3), lit), inside);
                    }
                }
                if (e < -0.24) c = lerp(half3(0.05, 0.06, 0.09), half3(0.13, 0.16, 0.22), saturate(-e - 0.3) + 0.3 * Hash(floor(float2(a * 60, e * 90 + _RsTime * 3))) * 0.4);
                // A street lamp
                float2 lamp = float2(atan2(sin(a - 2.85), cos(a - 2.85)), e - 0.02);
                c += half3(1.4, 0.95, 0.45) * (exp(-dot(lamp, lamp) * 900) + 0.22 * exp(-dot(lamp, lamp) * 40)) * _RsDay;
                if (abs(lamp.x) < 0.007 && lamp.y < 0 && lamp.y > -0.4) c = half3(0.03, 0.035, 0.05);
                // Rain falling in the air
                float2 s = float2(a * 55, e * 7 + _RsTime * 5); s.y += Hash(float2(floor(s.x), 1)) * 9;
                c += 0.09 * step(0.82, Hash(floor(s))) * smoothstep(0.18, 0.02, abs(frac(s.x) - 0.5)) * frac(s.y);
                return c;
            }

            // Still drops and runners: how much the view bends there, and a glint
            float3 Drops (float2 uv)
            {
                float3 o = 0;
                for (int k = 0; k < 2; k++)
                {
                    float size = k == 0 ? 0.028 : 0.06;
                    float2 q = uv / size, id = floor(q), f = frac(q) - 0.5;
                    float2 at = (float2(Hash(id), Hash(id + 17)) - 0.5) * 0.5;
                    float r = 0.1 + 0.2 * Hash(id + 5);
                    if (Hash(id + 9) > 0.5)
                    {
                        float2 d = (f - at) / r; float l = length(d);
                        if (l < 1) o = float3(-d * 0.45, smoothstep(0.4, 0, length(d - float2(-0.35, 0.4))) * 0.5 - smoothstep(0.55, 1, l) * 0.12);
                    }
                }
                float column = floor(uv.x / 0.075), speed = 0.09 + 0.2 * Hash(float2(column, 2));
                float x = (frac(uv.x / 0.075) - 0.5) * 0.075 + sin(uv.y * 40 + column) * 0.004;
                float y = frac((uv.y + _RsTime * speed) / 0.9 + Hash(float2(column, 4))) * 0.9;
                float2 drop = float2(x, y - 0.06) / float2(0.011, 0.016);
                if (length(drop) < 1) o = float3(-drop * 0.55, 0.22);
                else if (y > 0.06 && y < 0.3 && abs(x) < 0.004 * (1 - (y - 0.06) / 0.24)) o = float3(x * 80, 0, 0.08);
                return o;
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 d = normalize(input.world - _WorldSpaceCameraPos);
                float2 uv = float2(input.world.x, input.world.y);
                half3 c;
                if (_Pane < 0.5) c = Street(d) * _RsDay;
                else
                {
                    float3 drop = Drops(uv);
                    float3 bent = normalize(d + float3(drop.x, drop.y, 0) * 0.35);
                    c = Street(bent) * _RsDay + drop.z * (_RsDay * 0.5 + 0.08);
                    // Mist: on the drawing pane from its texture, elsewhere thin along the foot
                    float2 m = float2(0.5 - (input.world.x - _Area.x) / _Area.z, 0.5 + (input.world.y - _Area.y) / _Area.z);
                    float inside = _Area.w * step(abs(m.x - 0.5), 0.5) * step(abs(m.y - 0.5), 0.5);
                    float wet = saturate(0.25 - 0.3 * frac(input.world.y * 0.9) + 0.2 * Hash(floor(uv * 90)) * 0.3);
                    float cleared = 0;
                    if (inside > 0.5)
                    {
                        wet = SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, m, 0).r;
                        float edge = 0;
                        edge += SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, m + float2(0.012, 0), 0).r + SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, m - float2(0.012, 0), 0).r;
                        edge += SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, m + float2(0, 0.012), 0).r + SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, m - float2(0, 0.012), 0).r;
                        cleared = saturate(edge * 0.25 - wet);
                        // Water running down from the lines
                        float col = floor(m.x * 90);
                        if (Hash(float2(col, 8)) > 0.8)
                        {
                            float reach = 0.03 + 0.09 * Hash(float2(col, 3));
                            float above = SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, m + float2(0, reach * 0.5), 0).r * SAMPLE_TEXTURE2D_LOD(_Mist, sampler_Mist, m + float2(0, reach), 0).r;
                            if (above < 0.5 && abs(frac(m.x * 90) - 0.5) < 0.22) wet *= 0.45;
                        }
                    }
                    half3 blur = 0;
                    for (int i = 0; i < 4; i++) blur += Street(normalize(d + float3((i % 2) - 0.5, (i / 2) - 0.5, 0) * 0.09));
                    half3 pale = blur * 0.25 * _RsDay * 0.55 + half3(0.2, 0.235, 0.27) * (0.35 + 0.65 * _RsDay) + _RsLamp.rgb * _RsLamp.a * 0.035;
                    pale *= 0.96 + 0.08 * Hash(floor(uv * 260));
                    c = lerp(c, pale, saturate(wet) * 0.93);
                    c *= 1 - 0.45 * cleared;
                }
                return half4(c / (1 + max(max(c.r, c.g), c.b) * 0.26) * 1.12, 1);
            }
            ENDHLSL
        }
    }
}
