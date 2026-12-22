// Everything stands on flat ground, so a shadow is the thing itself, laid down along the light. Each pixel is darkened once
Shader "Hidden/FiveFirsts/Shadow"
{
    SubShader
    {
        Tags { "Queue" = "Geometry+20" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off Offset -1, -1
        Blend SrcAlpha OneMinusSrcAlpha
        Stencil { Ref 1 Comp NotEqual Pass Replace }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "FiveFirsts.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; };
            Varyings vert (Attributes v)
            {
                Varyings o; float3 n; half4 c;
                Place(v, o.at, n, c);
                float h = max(0, o.at.y);
                o.at = float3(o.at.x - _FfSun.x / _FfSun.y * h, 0.015, o.at.z - _FfSun.z / _FfSun.y * h);
                o.positionCS = TransformWorldToHClip(o.at);
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                float d = distance(i.at, _WorldSpaceCameraPos);
                return half4(_FfSky.rgb * 0.12, 0.5 * _FfSun.w * exp(-pow(max(0, d - 30) / 150, 1.6)));
            }
            ENDHLSL
        }
    }
}
