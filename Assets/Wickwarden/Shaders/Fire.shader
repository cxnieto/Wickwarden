Shader "Wickwarden/Fire"
{
    // a flame painted on a card that always faces the eye
    Properties
    {
        [HDR] _Hot ("Core", Color) = (3, 2.1, 0.9, 1)
        [HDR] _Edge ("Edge", Color) = (1.9, 0.6, 0.12, 1)
        _Seed ("Seed", Float) = 0
        _Life ("Strength", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        ZWrite Off Cull Off Blend One OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Lit.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Hot, _Edge; float _Seed, _Life;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };

            V Vert(A v)
            {
                V o;
                float3 at = TransformObjectToWorld(float3(0, 0, 0));
                float2 size = float2(length(TransformObjectToWorldDir(float3(1, 0, 0), false)), length(TransformObjectToWorldDir(float3(0, 1, 0), false)));
                float3 right = normalize(cross(float3(0, 1, 0), _WorldSpaceCameraPos - at));
                o.cs = TransformWorldToHClip(at + right * v.p.x * size.x + float3(0, 1, 0) * v.p.y * size.y);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float2 p = floor(float2(i.uv.x * 2 - 1, i.uv.y) * 22) / 22;
                float t = floor(_WickTime * 14) / 14;
                float n = Noise3(float3(p.x * 2.4 + _Seed, p.y * 2.6 - t * 2.6, _Seed)) * 0.7 + Noise3(float3(p.x * 5 + _Seed, p.y * 5 - t * 4, 7)) * 0.3;
                p.x += (n - 0.5) * p.y * 0.9;
                float body = (1 - p.y) * pow(saturate(p.y * 5 + 0.12), 0.5);
                float d = abs(p.x) / max(0.001, body * 0.72) + p.y * 0.35 + (n - 0.5) * 0.8;
                clip(0.96 * (0.25 + 0.75 * _Life) - d);
                half3 c = d < 0.42 ? _Hot.rgb : d < 0.7 ? lerp(_Hot.rgb, _Edge.rgb, 0.6) : _Edge.rgb;
                return half4(c, 0.55);
            }
            ENDHLSL
        }
    }
}
