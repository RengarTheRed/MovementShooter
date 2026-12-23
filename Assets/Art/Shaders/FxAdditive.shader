// Additive sprite for particles, tracers, trails and flashes. Works with Mats.Tint (_EmissionColor adds heat).
Shader "Station/FxAdditive"
{
    Properties
    {
        [MainTexture] _BaseMap("Sprite", 2D) = "white" {}
        [HDR] _BaseColor("Tint", Color) = (1,1,1,1)
        [HDR] _EmissionColor("Extra glow", Color) = (0,0,0,0)
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Dst blend (1 add, 10 alpha)", Float) = 1
        _NearFade("Fades out closer than this (metres, 0 = never)", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "PreviewType"="Plane" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One [_Dst] ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _EmissionColor; float _Dst; float _NearFade;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; float depth : TEXCOORD1; };
            V Vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; o.c = i.c; o.depth = o.p.w; return o; }
            half4 Frag(V i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half a = t.a * i.c.a * _BaseColor.a;
                // Shooting a wall at arm's length would otherwise fill the whole screen with the impact glow.
                if (_NearFade > 0) a *= lerp(0.05, 1, smoothstep(0.4, _NearFade, i.depth));
                return half4(t.rgb * i.c.rgb * (_BaseColor.rgb + _EmissionColor.rgb) * a, a);
            }
            ENDHLSL
        }
    }
}
