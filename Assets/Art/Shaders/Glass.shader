// Thin window / canopy glass: reflections on grazing angles, faint smudges, no refraction cost.
Shader "Station/Glass"
{
    Properties
    {
        _Tint("Tint (a = body opacity)", Color) = (0.35,0.55,0.65,0.05)
        [HDR] _Rim("Rim glow", Color) = (0,0,0,0)
        _DetailTex("Smudges", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_DetailTex); SAMPLER(sampler_DetailTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint; half4 _Rim;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            V Vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 Frag(V i, bool face : SV_IsFrontFace) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.w); float3 n = normalize(i.n) * (face ? 1 : -1);
                half f = 0.02 + 0.5 * pow(1 - saturate(dot(v, n)), 4);
                half4 enc = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, reflect(-v, n), 1);
                half3 refl = DecodeHDREnvironment(enc, unity_SpecCube0_HDR);
                float2 uv = abs(n.x) > 0.5 ? i.w.zy : i.w.xy; half4 d = SAMPLE_TEXTURE2D(_DetailTex, sampler_DetailTex, uv * 0.4);
                half a = saturate(_Tint.a + f * 0.5 + 0.0);
                half3 c = _Tint.rgb * _Tint.a + refl * f + d.g * 0.004 * _Tint.rgb + _Rim.rgb * f;
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
