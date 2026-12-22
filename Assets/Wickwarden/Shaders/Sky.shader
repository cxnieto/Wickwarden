Shader "Wickwarden/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.05, 0.06, 0.12, 1)
        _Low ("Horizon", Color) = (0.13, 0.15, 0.24, 1)
        _Moon ("Moon", Color) = (0.95, 0.9, 0.75, 1)
        _MoonAt ("Moon direction", Vector) = (0.4, 0.45, 0.8, 0)
        _Night ("Night", Range(0, 1)) = 1
        _Blood ("Boss night", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Lit.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Low, _Moon; float4 _MoonAt; float _Night, _Blood;
            CBUFFER_END
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }

            half4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d);
                float up = saturate(d.y);
                half3 c = lerp(_Low.rgb, _Top.rgb, saturate(floor(pow(up, 0.55) * 14 + Bayer(i.cs.xy)) / 14));
                float m = dot(d, normalize(_MoonAt.xyz));
                half3 moon = lerp(_Moon.rgb, half3(1.0, 0.22, 0.12), _Blood);
                float disc = smoothstep(0.9969, 0.9973, m);
                float crater = Noise3(d * 34) * 0.35 + 0.72;
                float3 star = floor(d * 130);
                half twinkle = step(0.9972, Hash(star)) * (0.5 + 0.5 * sin(_WickTime * 2 + Hash(star + 3) * 40)) * step(0.06, d.y);
                c += twinkle * _Night * (1 - disc) * 0.8;
                c = lerp(c, moon * crater * 1.5, disc * _Night);
                c += moon * pow(saturate(m), 60) * 0.35 * _Night;
                float2 q = d.xz / (d.y + 0.22);
                float cloud = Noise3(float3(q * 1.3 + _WickTime * 0.012, 0)) * 0.6 + Noise3(float3(q * 3.1 + _WickTime * 0.02, 5)) * 0.4;
                cloud = smoothstep(0.48, 0.72, cloud) * saturate(d.y * 5);
                half3 lit = _Low.rgb * 1.35 + moon * pow(saturate(m), 7) * 0.5 * _Night;
                c = lerp(c, lit, floor(cloud * 5 + Bayer(i.cs.xy)) / 5 * 0.6);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
