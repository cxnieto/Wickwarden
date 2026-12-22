Shader "Wickwarden/Retro"
{
    Properties
    {
        [MainTexture] _BaseMap ("Colour, glow in alpha", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Glow", Float) = 2.2
        _Flash ("Hit", Range(0, 1)) = 0
        _Melt ("Melted", Range(0, 1)) = 0
        _Heat ("On fire", Range(0, 1)) = 0
        _Cold ("Chilled", Range(0, 1)) = 0
        _Gold ("Golden", Range(0, 1)) = 0
        _Sway ("Sway in the wind", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Lit.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor;
            float _Glow, _Flash, _Melt, _Heat, _Cold, _Gold, _Sway;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

        // melting wax: the body sinks, spreads and drips
        float3 Move(A v, float3 ws)
        {
            float3 root = TransformObjectToWorld(float3(0, 0, 0));
            if (_Sway > 0)
            {
                float h = max(0, ws.y - root.y);
                ws.xz += float2(sin(_WickTime * 1.1 + root.x), cos(_WickTime * 0.9 + root.z)) * h * h * _Sway * 0.004;
            }
            if (_Melt > 0)
            {
                float h = max(0, ws.y - root.y);
                float drip = Noise3(float3(ws.xz * 5, 3));
                ws.y = root.y + h * pow(saturate(1 - _Melt), 1.4 + drip * 1.2) + 0.02;
                ws.xz = root.xz + (ws.xz - root.xz) * (1 + _Melt * (0.9 + drip * 0.8));
            }
            return ws;
        }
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
            #pragma multi_compile_instancing

            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float fog : TEXCOORD3; };

            V Vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.ws = Move(v, TransformObjectToWorld(v.p.xyz));
                o.cs = Snap(TransformWorldToHClip(o.ws));
                o.n = TransformObjectToWorldNormal(v.n);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 Frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 c = t.rgb * _BaseColor.rgb;
                half grey = dot(c, half3(0.3, 0.5, 0.2));
                c = lerp(c, grey * half3(2.3, 1.45, 0.35), _Gold);
                c = lerp(c, grey * half3(0.55, 0.95, 1.35), _Cold * 0.8);
                half3 o = Lit(c, i.ws, normalize(i.n), i.cs, 0.12);
                o += t.rgb * t.a * _Glow * (1 - _Melt);
                half lick = saturate(Noise3(float3(i.ws.xz * 15, i.ws.y * 9 - _WickTime * 8)) * 2.2 - 0.95);
                o += _Heat * half3(1.0, 0.34, 0.06) * lick;
                half rim = pow(1 - saturate(dot(normalize(i.n), normalize(_WorldSpaceCameraPos - i.ws))), 2.5);
                o += _Gold * rim * half3(1.5, 0.85, 0.15);
                o = lerp(o, half3(1.5, 1.35, 1.1), _Flash * 0.75);
                return half4(MixFog(o, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment Nothing
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 ShadowVert(A v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = Move(v, TransformObjectToWorld(v.p.xyz));
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, TransformObjectToWorldNormal(v.n), _LightDirection)));
            }
            half4 Nothing() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            float4 DepthVert(A v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return Snap(TransformWorldToHClip(Move(v, TransformObjectToWorld(v.p.xyz)))); }
            half4 DepthFrag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }
    }
}
