// Three kinds of thing with one light: bodies that bend, balls and limbs placed by a list, and what grows
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float4 _CapA[48], _CapB[48], _CapC[48]; // from + radius, to + radius, colour + glow
float4 _Bend; // phase, sway, yaw and pitch of the head
float4 _Body; // half length, height of the neck, scale, length of the neck
float4 _Kind; // 0 body, 1 list, 2 plant
float4 _FfSun, _FfSunColor, _FfSky, _FfFog, _FfGlow, _FfGlowColor, _FfEye;

struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };

float3 Pitch(float3 p, float a) { float s, c; sincos(a, s, c); return float3(p.x, p.y * c - p.z * s, p.y * s + p.z * c); }
float3 Yaw(float3 p, float a) { float s, c; sincos(a, s, c); return float3(p.x * c + p.z * s, p.y, p.z * c - p.x * s); }

void Place(Attributes v, out float3 at, out float3 n, out half4 color)
{
    float3 p = v.positionOS.xyz;
    n = v.normalOS;
    color = v.color;
    if (_Kind.x < 0.5)
    {
        float s = _Body.z, back = saturate((0.3 * _Body.x - p.z) / (_Body.x + s));
        p.x += sin(p.z / s * 2 + _Bend.x) * _Bend.y * s * back * back;
        float3 base = float3(0, _Body.y, _Body.x * 0.75), q = p - base;
        float w = saturate((q.z * 0.5 + q.y * 0.86) / (_Body.w + 0.1 * s)) * saturate((p.z - _Body.x * 0.4) / (_Body.x * 0.4));
        w = w * w * (3 - 2 * w);
        p = base + Yaw(Pitch(q, _Bend.w * w), _Bend.z * w);
        n = Yaw(Pitch(n, _Bend.w * w), _Bend.z * w);
        at = TransformObjectToWorld(p);
        n = TransformObjectToWorldDir(n);
    }
    else if (_Kind.x < 1.5)
    {
        int i = (int)(v.uv.x + 0.5);
        float4 a = _CapA[i], b = _CapB[i];
        float3 y = b.xyz - a.xyz;
        float l = length(y);
        y = l > 1e-4 ? y / l : float3(0, 1, 0);
        float3 x = normalize(cross(y, abs(y.z) < 0.9 ? float3(0, 0, 1) : float3(1, 0, 0))), z = cross(x, y);
        n = x * p.x + y * p.y + z * p.z;
        at = lerp(a.xyz, b.xyz, v.uv.y) + n * lerp(a.w, b.w, v.uv.y);
        color = half4(_CapC[i].rgb, 1 + _CapC[i].a);
    }
    else
    {
        at = p;
        at.xz += sin(_Time.y * 1.7 + p.xz * 0.6) * 0.05 * v.uv.y;
    }
}

half3 Haze(half3 color, float3 at)
{
    float d = distance(at, _WorldSpaceCameraPos);
    return lerp(color, _FfFog.rgb, saturate(1 - exp(-pow(max(0, d - 30) / 150, 1.6))));
}

half3 Glow(float3 at) { float3 d = _FfGlow.xyz - at; return _FfGlowColor.rgb * (_FfGlow.w / (1 + dot(d, d) * 0.6)); }
