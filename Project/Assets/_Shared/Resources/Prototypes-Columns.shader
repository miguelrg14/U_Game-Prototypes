// A world of square columns and the boxes in it. Shadows come from walking the map of heights, cell by cell, from the
// point towards the sun, each lamp and the torch: exact edges, no shadow maps, and it runs in a browser.
Shader "Hidden/Prototypes/Columns"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_LAMPS 8
            #define MAX_BODIES 12

            Texture2D<float> _Heights;
            float4 _World; // cells across, cells deep, highest column
            float4 _SunDirection, _FogRange, _TorchPlace, _TorchDirection;
            half4 _SunColor, _Ambient, _Fog, _TorchColor;
            float4 _LampPlace[MAX_LAMPS], _LampColor[MAX_LAMPS];
            float4 _Body[MAX_BODIES];
            int _Lamps, _Bodies;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float4 extra : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 extra : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; };

            Varyings vert (Attributes input)
            {
                Varyings output;
                output.positionWS = input.positionOS.xyz;
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = input.normalOS;
                output.color = input.color;
                output.extra = input.extra.xyz;
                return output;
            }

            // 1 when nothing stands between a point and the light. The first cell is skipped: a column cannot hide from
            // itself, and boxes that stand for a column are a little smaller than it.
            half Reaches (float3 from, float3 dir, float far)
            {
                float2 flat = abs(dir.xz) < 1e-5 ? 1e-5 : dir.xz;
                int2 cell = (int2)floor(from.xz);
                int2 turn = flat > 0.0 ? 1 : -1;
                float2 each = 1.0 / abs(flat);
                float2 next = (flat > 0.0 ? floor(from.xz) + 1.0 - from.xz : from.xz - floor(from.xz)) * each;
                [loop] for (int k = 0; k < 48; k++)
                {
                    float t = min(next.x, next.y);
                    float y = from.y + dir.y * t;
                    if (t >= far || y > _World.z) return 1.0;
                    if (next.x < next.y) { cell.x += turn.x; next.x += each.x; }
                    else { cell.y += turn.y; next.y += each.y; }
                    if (any(cell < 0) || any(cell >= (int2)_World.xy)) return 1.0;
                    // The lowest the ray gets inside the cell decides
                    float leave = min(min(next.x, next.y), far);
                    if (min(y, from.y + dir.y * leave) < _Heights.Load(int3(cell, 0)) - 0.001) return 0.0;
                }
                return 1.0;
            }

            float Hash (float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            // Joints between bricks, slabs or planks, and a slightly different tone for each piece
            half Surface (float3 p, float3 n, float kind)
            {
                // Interpolated, it is 2.0 give or take a hair, which is enough to change every hash below from pixel to pixel
                kind = round(kind);
                if (kind < 0.5) return 1.0;
                float2 uv = abs(n.y) > 0.5 ? p.xz : abs(n.x) > 0.5 ? p.zy : p.xy;
                // Joints fade out before they are thinner than a pixel. Measured before the rows are shifted, or every shift would show
                float wide = max(fwidth(uv.x), fwidth(uv.y));
                float2 size = kind < 1.5 ? float2(0.9, 0.4) : kind < 2.5 ? float2(1.0, 1.0) : float2(2.2, 0.25);
                float row = floor(uv.y / size.y);
                if (kind < 1.5 || kind > 2.5) uv.x += row * size.x * 0.37;
                float2 piece = floor(uv / size), at = (uv / size - piece) * size;
                float edge = min(min(at.x, size.x - at.x), min(at.y, size.y - at.y));
                half joint = lerp(0.62, 1.0, smoothstep(0.012, 0.03 + wide, edge));
                joint = lerp(joint, 0.96, saturate(wide * 14.0 - 0.3));
                return joint * lerp(0.86, 1.08, Hash(piece + kind * 17.0)) * lerp(0.95, 1.04, Hash(floor(uv * 12.0)));
            }

            half4 frag (Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS), p = input.positionWS;
                half3 albedo = pow(abs(input.color.rgb), 2.2) * Surface(p, n, input.extra.z);
                float3 from = p + n * 0.012;
                half open = input.extra.x;
                // Upward faces go dark under whoever stands on them or a little above
                if (n.y > 0.5)
                    [loop] for (int b = 0; b < _Bodies; b++)
                    {
                        float3 gap = p - _Body[b].xyz;
                        float under = -gap.y;
                        if (under > -0.05 && under < 2.5) open *= 1.0 - 0.6 * (1.0 - under / 2.5) * smoothstep(1.0, 0.3, length(gap.xz) / _Body[b].w);
                    }

                half3 light = _Ambient.rgb * open * (0.72 + 0.28 * n.y);
                half facing = dot(n, _SunDirection.xyz);
                if (facing > 0.0 && _SunColor.r + _SunColor.g > 0.001) light += _SunColor.rgb * facing * Reaches(from, _SunDirection.xyz, 1000.0) * lerp(1.0, open, 0.6);

                [loop] for (int i = 0; i < _Lamps; i++)
                {
                    float3 to = _LampPlace[i].xyz - p;
                    float d = length(to), reach = _LampPlace[i].w;
                    if (d >= reach) continue;
                    to /= max(d, 1e-4);
                    half f = saturate(dot(n, to) * 0.8 + 0.2);
                    half fall = 1.0 - d / reach;
                    if (f > 0.0) light += _LampColor[i].rgb * f * fall * fall * Reaches(from, to, d) * lerp(1.0, open, 0.5);
                }

                if (_TorchColor.r + _TorchColor.g + _TorchColor.b > 0.001)
                {
                    float3 to = _TorchPlace.xyz - p;
                    float d = length(to);
                    to /= max(d, 1e-4);
                    float cone = dot(-to, _TorchDirection.xyz);
                    if (d < _TorchPlace.w && cone > _TorchDirection.w)
                    {
                        half rim = saturate((cone - _TorchDirection.w) / (1.0 - _TorchDirection.w));
                        half fall = 1.0 - d / _TorchPlace.w;
                        light += _TorchColor.rgb * saturate(dot(n, to) * 0.75 + 0.25) * smoothstep(0.0, 0.35, rim) * (0.55 + 0.45 * rim) * fall * fall * Reaches(from, to, d);
                    }
                }

                half3 lit = albedo * light + albedo * input.extra.y * 1.6;
                half fog = saturate((distance(p, GetCameraPositionWS()) - _FogRange.x) / (_FogRange.y - _FogRange.x));
                return half4(lerp(lit, _Fog.rgb, fog * fog), 1.0);
            }
            ENDHLSL
        }
    }
}
