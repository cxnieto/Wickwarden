Shader "Wickwarden/Ground"
{
    Properties
    {
        _Grass ("Grass", 2D) = "gray" {}
        _Dirt ("Dirt", 2D) = "gray" {}
        _Cobble ("Cobble", 2D) = "gray" {}
        _Field ("Field", 2D) = "gray" {}
        _Tile ("Tiles per metre", Float) = 0.34
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Lit.hlsl"
        TEXTURE2D(_Grass); TEXTURE2D(_Dirt); TEXTURE2D(_Cobble); TEXTURE2D(_Field); SAMPLER(sampler_Grass);
        CBUFFER_START(UnityPerMaterial)
            float _Tile;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : TEXCOORD2; float fog : TEXCOORD3; };

            V Vert(A v)
            {
                V o;
                o.ws = TransformObjectToWorld(v.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(v.n);
                o.c = v.c;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                float2 uv = i.ws.xz * _Tile;
                half edge = Noise3(float3(i.ws.xz * 1.7, 0)) * 0.5 + Bayer(i.cs.xy) * 0.2 - 0.35;
                half3 c = SAMPLE_TEXTURE2D(_Grass, sampler_Grass, uv).rgb;
                c = lerp(c, SAMPLE_TEXTURE2D(_Field, sampler_Grass, uv).rgb, step(0.5, i.c.b + edge));
                c = lerp(c, SAMPLE_TEXTURE2D(_Dirt, sampler_Grass, uv).rgb, step(0.5, i.c.r + edge));
                c = lerp(c, SAMPLE_TEXTURE2D(_Cobble, sampler_Grass, uv * 0.8).rgb, step(0.5, i.c.g + edge));
                return half4(MixFog(Lit(c * i.c.a, i.ws, normalize(i.n), i.cs, 0.05), i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(A v) : SV_POSITION { return TransformObjectToHClip(v.p.xyz); }
            half4 DepthFrag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }
    }
}
