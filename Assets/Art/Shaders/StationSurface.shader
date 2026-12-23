// Hard-surface shader shared by the whole station, the guns and the props. One material draws painted
// panels, bare metal, rubber, lights and screens: each face picks a palette slot through uv0.x.
Shader "Station/Surface"
{
    Properties
    {
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [HDR] _EmissionColor("Added glow", Color) = (0,0,0,0)
        _PaintA("Paint A (light)", Color) = (0.55,0.58,0.62,1)
        _PaintB("Paint B (dark)", Color) = (0.17,0.19,0.23,1)
        _Accent("Accent paint", Color) = (0.1,0.45,0.6,1)
        [HDR] _Glow("Accent glow", Color) = (0.2,2.2,3,1)
        [HDR] _LightGlow("Light fixtures", Color) = (4,4,4,1)
        _FloorTint("Floor plates", Color) = (0.22,0.23,0.26,1)
        _DetailTex("Detail (grime, scratches, fine, wear)", 2D) = "gray" {}
        [NoScaleOffset] _DetailNormal("Detail normal", 2D) = "bump" {}
        _DetailScale("Detail scale", Float) = 1
        [Toggle] _ObjectSpace("Object space detail (moving things)", Float) = 0
        _Wear("Edge wear", Range(0,1.5)) = 0.8
        _Grime("Grime", Range(0,1.5)) = 0.7
        _NormalStrength("Normal strength", Range(0,1)) = 0.16
        _Gloss("Gloss", Range(0,1.5)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "UniversalMaterialType"="Lit" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #include "StationSurface.hlsl"
            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DistanceFog.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 staticLightmapUV : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float3 detailPos : TEXCOORD3;
                half3 detailNormal : TEXCOORD4;
                half4 color : TEXCOORD5;
                nointerpolation half4 base : TEXCOORD6;
                nointerpolation half4 surface : TEXCOORD7;
            #if USE_LIGHTMAP_UV_INTERPOLATOR
                float2 staticLightmapUV : LIGHTMAPUV;
            #endif
            #if USE_VERTEX_SH_INTERPOLATOR
                half3 vertexSH : VERTEXSH;
            #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                VertexPositionInputs v = GetVertexPositionInputs(i.positionOS.xyz);
                o.positionCS = v.positionCS;
                o.positionWS = v.positionWS;
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.detailPos = _ObjectSpace > 0.5 ? i.positionOS.xyz : v.positionWS;
                o.detailNormal = _ObjectSpace > 0.5 ? i.normalOS : o.normalWS;
                o.color = i.color;
                StationPalette(i.uv.x, o.base, o.surface);
            #if USE_LIGHTMAP_UV_INTERPOLATOR
                #ifdef LIGHTMAP_ON
                o.staticLightmapUV = i.staticLightmapUV * unity_LightmapST.xy + unity_LightmapST.zw;
                #endif
            #endif
            #if USE_VERTEX_SH_INTERPOLATOR
                #ifndef LIGHTMAP_ON
                o.vertexSH = SampleProbeSHVertex(v.positionWS, o.normalWS, GetWorldSpaceNormalizeViewDir(v.positionWS));
                #endif
            #endif
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                StationPoint sp;
                sp.detailPos = i.detailPos; sp.detailNormal = normalize(i.detailNormal); sp.color = i.color; sp.base = i.base; sp.surface = i.surface;
                SurfaceData s; half3 dn;
                StationSurfaceData(sp, s, dn);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                half3 n = normalize(i.normalWS);
                half3 delta = dn - sp.detailNormal;
                if (_ObjectSpace > 0.5) delta = TransformObjectToWorldDir(delta, false);
                d.normalWS = normalize(n + delta);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.preExposureMultiplier = GetPreExposureMultiplier();

                GIParams gi = (GIParams)0;
            #if USE_LIGHTMAP_UV_INTERPOLATOR
                gi.staticLightmapUV = i.staticLightmapUV;
            #endif
            #if USE_VERTEX_SH_INTERPOLATOR
                gi.vertexSH = i.vertexSH;
            #endif
                gi.positionWS = i.positionWS;
                gi.normalWS = d.normalWS;
                gi.viewDirWS = d.viewDirectionWS;
                gi.positionSS = i.positionCS.xy;
                InitializeBakedGI(gi, d.bakedGI, d.shadowMask);

                half4 c = UniversalFragmentPBR(d, s);
                c.rgb = BlendDistanceFog(c.rgb, i.positionCS);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "StationSurface.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 w = TransformObjectToWorld(i.p.xyz); float3 n = TransformObjectToWorldNormal(i.n);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - w);
            #else
                float3 l = _LightDirection;
            #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, l)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "StationSurface.hlsl"
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(A i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.p.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "StationSurface.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half3 n : TEXCOORD0; };
            V Vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 Frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }

        Pass
        {
            Name "Meta"
            Tags { "LightMode"="Meta" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature EDITOR_VISUALIZATION
            #include "StationSurface.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; half4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; half4 c : TEXCOORD2; nointerpolation half4 base : TEXCOORD3; nointerpolation half4 surface : TEXCOORD4; };
            V Vert(A i)
            {
                V o; o.p = UnityMetaVertexPosition(i.p.xyz, i.uv1, i.uv2);
                o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; StationPalette(i.uv.x, o.base, o.surface); return o;
            }
            half4 Frag(V i) : SV_Target
            {
                StationPoint sp; sp.detailPos = i.w; sp.detailNormal = normalize(i.n); sp.color = i.c; sp.base = i.base; sp.surface = i.surface;
                SurfaceData s; half3 dn; StationSurfaceData(sp, s, dn);
                MetaInput m = (MetaInput)0;
                m.Albedo = lerp(s.albedo, s.albedo * 0.6, s.metallic);
                m.Emission = s.emission;
                return UnityMetaFragment(m);
            }
            ENDHLSL
        }
    }
}
