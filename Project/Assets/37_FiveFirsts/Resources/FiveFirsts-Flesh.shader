Shader "Hidden/FiveFirsts/Flesh"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "FiveFirsts.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 n : TEXCOORD0; float3 at : TEXCOORD1; half4 color : COLOR; };
            Varyings vert (Attributes v) { Varyings o; Place(v, o.at, o.n, o.color); o.positionCS = TransformWorldToHClip(o.at); return o; }
            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.n), v = normalize(_WorldSpaceCameraPos - i.at), l = _FfSun.xyz;
                if (_Kind.x > 1.5)
                {
                    // What grows between the camera and whoever is being looked at lets itself be seen through
                    float3 way = _FfEye.xyz - _WorldSpaceCameraPos;
                    float far = length(way), along = dot(i.at - _WorldSpaceCameraPos, way / far), off = length(i.at - _WorldSpaceCameraPos - way / far * along);
                    float hide = saturate(1.6 - off / (0.9 + 0.06 * far)) * step(along, far - _FfEye.w);
                    clip(frac(52.98 * frac(dot(floor(i.positionCS.xy), float2(0.0671, 0.00584)))) - hide * 0.93);
                }
                half open = saturate(i.color.a), glow = max(0, i.color.a - 1);
                half lit = saturate((dot(n, l) + 0.25) / 1.25);
                half3 light = _FfSunColor.rgb * lit * lerp(0.5, 1, open) + _FfSky.rgb * (0.6 + 0.4 * n.y) * lerp(0.35, 1, open) + Glow(i.at);
                half3 c = i.color.rgb * light;
                half shine = _Kind.x > 1.5 ? 0 : 1;
                c += pow(saturate(dot(n, normalize(l + v))), 40) * 0.22 * shine * open * _FfSunColor.rgb;
                c += pow(1 - saturate(dot(n, v)), 3) * 0.35 * shine * open * _FfSky.rgb;
                c = lerp(c, i.color.rgb * 1.6, saturate(glow));
                return half4(Haze(c, i.at), 1);
            }
            ENDHLSL
        }
    }
}
