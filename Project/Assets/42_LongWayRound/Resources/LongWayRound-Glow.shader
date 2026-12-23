// What is not cloth: _Kind 0 threads and specks, 1 the inside of a tear, 2 the sky
Shader "Hidden/Prototypes/LongWayRound-Glow"
{
    Properties
    {
        _Kind ("0 ribbon, 1 tear, 2 sky", Float) = 0
        _Open ("How open the tear is", Float) = 1
        _ZWrite ("Writes depth", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off ZWrite [_ZWrite]
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float _Kind, _Open;
            float4 _LwUp, _LwMoon;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 world : TEXCOORD0; float4 color : COLOR; float4 uv : TEXCOORD1; };

            Varyings vert (Attributes input)
            {
                Varyings o; o.world = TransformObjectToWorld(input.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.world); o.color = input.color; o.uv = input.uv; return o;
            }

            float hash (float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise (float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            half4 tear (Varyings input)
            {
                float2 p = input.uv.xy; // along, across
                float lens = _Open * max(0, 1 - p.x * p.x);
                float fray = (noise(float2(p.x * 17, p.y * 5)) - 0.5) * 0.17 + (noise(float2(p.x * 43, 3)) - 0.5) * 0.09;
                float d = lens + fray - abs(p.y);
                clip(d + 0.1);
                float3 view = normalize(input.world - _WorldSpaceCameraPos), n = normalize(input.world);
                float down = max(0.25, -dot(view, n));
                float3 c = lerp(float3(0.17, 0.03, 0.3), float3(0.015, 0.0, 0.06), saturate(d * 1.8));
                for (int i = 1; i <= 3; i++)
                {
                    // stars at three depths slide past each other
                    float3 deep = input.world + view * (i * 0.55 / down);
                    float2 g = float2(dot(deep, float3(0.8, 0.36, 0.48)), dot(deep, float3(-0.3, 0.9, -0.31))) * (3.5 + i * 1.3) + dot(deep, float3(0.5, -0.2, -0.84)) * 2;
                    float2 cell = floor(g), f = frac(g) - 0.5; float h = hash(cell + i * 19);
                    float spark = saturate(1 - length(f - (float2(hash(cell + 1.7), hash(cell + 4.1)) - 0.5) * 0.6) * 7);
                    c += step(0.74, h) * spark * (0.6 + 0.4 * sin(_Time.y * 3 + h * 40)) * float3(0.8, 0.6, 1) * (1.3 - i * 0.25);
                }
                float edge = saturate(1 - abs(d) / 0.1);
                c = lerp(c, float3(1.2, 0.55, 1.1), edge * edge);
                // loose threads at the lip
                float alpha = d > 0 ? 1 : saturate(1 + d / 0.1) * step(0.55, noise(float2(p.x * 60, p.y * 8)));
                if (d < 0) c = float3(0.95, 0.8, 0.9);
                return half4(c, alpha);
            }

            float cross_ (float2 f, float size) { float2 a = abs(float2(f.x + f.y, f.x - f.y)); return saturate((0.035 - min(a.x, a.y)) * 40) * step(max(abs(f.x), abs(f.y)), size); }

            half4 sky (Varyings input)
            {
                float3 d = normalize(input.world - _WorldSpaceCameraPos);
                float high = dot(d, _LwUp.xyz);
                float3 c = lerp(float3(1.0, 0.66, 0.5), float3(0.98, 0.79, 0.6), smoothstep(-0.55, -0.2, high));
                c = lerp(c, float3(0.45, 0.66, 0.68), smoothstep(-0.2, 0.25, high));
                c = lerp(c, float3(0.13, 0.27, 0.42), smoothstep(0.15, 0.95, high));
                // cross stitches for stars, on the faces of a box
                float3 a = abs(d); float2 q = a.x > a.y && a.x > a.z ? d.yz / a.x : a.y > a.z ? d.zx / a.y + 3 : d.xy / a.z + 7;
                float2 cell = floor(q * 11), f = frac(q * 11) - 0.5; float h = hash(cell);
                if (h > 0.72) c = lerp(c, float3(1, 0.96, 0.85), cross_(f - (float2(hash(cell + 2), hash(cell + 5)) - 0.5) * 0.55, 0.09 + 0.07 * hash(cell + 9)) * smoothstep(-0.25, 0.4, high) * 0.9);
                // the moon is a big button
                float3 m = normalize(_LwMoon.xyz), x = normalize(cross(float3(0, 1, 0.01), m)), y = cross(m, x);
                float2 p = float2(dot(d, x), dot(d, y)) / 0.13; float r = length(p);
                if (dot(d, m) > 0 && r < 1.5)
                {
                    c += float3(0.25, 0.2, 0.1) * saturate(1.5 - r) * 0.8;
                    float disc = saturate((1 - r) * 60);
                    float3 face = float3(0.99, 0.9, 0.68) * (r > 0.76 ? 1.04 : 0.95) * (1 - 0.12 * saturate(1 - abs(r - 0.74) * 18));
                    float hole = min(length(abs(p) - 0.22), 1);
                    face = lerp(face, float3(0.55, 0.42, 0.4), saturate((0.115 - hole) * 60));
                    float thread = min(abs(p.x - p.y), abs(p.x + p.y));
                    face = lerp(face, float3(0.86, 0.3, 0.3), saturate((0.055 - thread) * 40) * step(max(abs(p.x), abs(p.y)), 0.23));
                    c = lerp(c, face, disc);
                }
                return half4(c * c, 1);
            }

            half4 frag (Varyings input) : SV_Target
            {
                if (_Kind > 1.5) return sky(input);
                if (_Kind > 0.5) { half4 t = tear(input); return half4(t.rgb * t.rgb, t.a); }
                float4 c = input.color;
                if (input.uv.w > 0.5)
                {
                    float r = length(input.uv.xy); clip(1 - r); c.a *= saturate((1 - r) * 4);
                }
                else
                {
                    if (input.uv.z > 0) clip(0.6 - frac(input.uv.x / input.uv.z));
                    c.a *= saturate((1 - abs(input.uv.y)) * 3);
                }
                return half4(c.rgb * c.rgb, c.a);
            }
            ENDHLSL
        }
    }
}
