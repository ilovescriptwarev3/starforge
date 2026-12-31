// Panel texture (UV0) x colour palette (UV2), with a mask choosing where the palette colour shows.
Shader "Starforge/Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Panel texture (UV0)", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [NoScaleOffset] _SwatchMap("Colour palette (UV2)", 2D) = "white" {}
        [NoScaleOffset] _MaskMap("Palette mask (UV0, red)", 2D) = "white" {}
        [NoScaleOffset] _EmissionMap("Glow mask (UV0)", 2D) = "black" {}
        [HDR] _EmissionColor("Glow colour", Color) = (0,0,0,1)
        [NoScaleOffset] _DetailMap("Detail (UV0)", 2D) = "gray" {}
        _DetailTiling("Detail tiling", Float) = 1
        _DetailAmount("Detail amount", Range(0,1)) = 0
        [NoScaleOffset] _TeamMask("Team mask (UV1: red neutral, green home, blue away)", 2D) = "black" {}
        [Toggle] _UseTeam("Use team colours", Float) = 0
        _TeamBase("Neutral", Color) = (1,1,1,1)
        _TeamHome("Home", Color) = (.6,0,.9,1)
        _TeamAway("Away", Color) = (0,.9,.05,1)
        [Toggle] _GlowSwatch("Glow uses the palette colour", Float) = 0
        [Toggle] _GlowThird("Glow mask uses the third map (UV2)", Float) = 0
        _GlowUV("Glow map size.xy offset.zw, as in the game", Vector) = (1,1,0,0)
        _Smoothness("Smoothness", Range(0,1)) = 0.4
        _Metallic("Metallic", Range(0,1)) = 0
        _Cutoff("Alpha cutoff", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [HideInInspector] _SrcBlend("Src", Float) = 1
        [HideInInspector] _DstBlend("Dst", Float) = 0
        [HideInInspector] _ZWrite("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_SwatchMap); SAMPLER(sampler_SwatchMap);
        TEXTURE2D(_MaskMap); TEXTURE2D(_EmissionMap); TEXTURE2D(_DetailMap); TEXTURE2D(_TeamMask);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _EmissionColor;
            half4 _TeamBase; half4 _TeamHome; half4 _TeamAway; half _DetailTiling; half _DetailAmount; half _UseTeam; half4 _GlowUV; half _GlowThird; half _GlowSwatch; half _Smoothness; half _Metallic; half _Cutoff; half _Cull; half _SrcBlend; half _DstBlend; half _ZWrite;
        CBUFFER_END
        half3 KitAlbedo(float2 uv, float2 uvSwatch, float2 uvMask)
        {
            half3 panel = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
            half3 swatch = SAMPLE_TEXTURE2D(_SwatchMap, sampler_SwatchMap, uvSwatch).rgb;
            half mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uv).r;
            half3 c = panel * lerp(half3(1,1,1), swatch, mask) * _BaseColor.rgb;
            half3 detail = SAMPLE_TEXTURE2D(_DetailMap, sampler_BaseMap, uv * _DetailTiling).rgb; c *= lerp(half3(1,1,1), detail * 1.5, _DetailAmount);
            half3 t = SAMPLE_TEXTURE2D(_TeamMask, sampler_SwatchMap, uvMask).rgb; half3 team = lerp(lerp(_TeamBase.rgb, _TeamHome.rgb, t.g), _TeamAway.rgb, t.b); return c * lerp(half3(1,1,1), team, _UseTeam);
        }
        float _StationExposureBias;
        half3 KitEmission(float2 uv, float2 uvSwatch)
        {
            half3 c = SAMPLE_TEXTURE2D(_SwatchMap, sampler_SwatchMap, uvSwatch).rgb, m;
            if (_GlowThird > .5) m = SAMPLE_TEXTURE2D_LOD(_EmissionMap, sampler_LinearClamp, float2(uvSwatch.x * _GlowUV.x + _GlowUV.z, 1 - ((1 - uvSwatch.y) * _GlowUV.y + _GlowUV.w)), 0).rgb;   // counter strips: never wrap round the edge
            else m = SAMPLE_TEXTURE2D(_EmissionMap, sampler_BaseMap, uv).rgb;
            return m * lerp(_EmissionColor.rgb, c * 2, _GlowSwatch);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" }
            Blend [_SrcBlend] [_DstBlend] ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "StationLight.hlsl"
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; float2 lm:TEXCOORD1; float2 uv2:TEXCOORD2; half4 col:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { half3 col:COLOR; float2 mk:TEXCOORD5; float4 cs:SV_POSITION; float4 uv:TEXCOORD0; float3 ws:TEXCOORD1; half3 n:TEXCOORD2; DECLARE_LIGHTMAP_OR_SH(lm, sh, 3); half fog:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o = (V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                o.uv = float4(TRANSFORM_TEX(i.uv, _BaseMap), i.uv2);
                OUTPUT_LIGHTMAP_UV(i.lm, unity_LightmapST, o.lm);
                #ifndef LIGHTMAP_ON
                o.sh = SampleSHVertex(o.n);
                #endif
                o.fog = ComputeFogFactor(o.cs.z); o.mk = i.lm; o.col = i.col.rgb * i.col.rgb; /* paint, stored roughly gamma */ return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).a;
                clip(alpha - _Cutoff + 0.0001);
                #ifdef LIGHTMAP_ON   // the game's own baked light, stored as plain HDR colour
                half3 baked = SAMPLE_TEXTURE2D(unity_Lightmap, samplerunity_Lightmap, i.lm).rgb * (1 + _StationExposureBias);
                return half4(MixFog(KitAlbedo(i.uv.xy, i.uv.zw, i.mk) * i.col * baked + KitEmission(i.uv.xy, i.uv.zw), i.fog), _BaseColor.a);
                #endif
                if (_StationGrid > .5) return half4(MixFog(KitAlbedo(i.uv.xy, i.uv.zw, i.mk) * i.col * StationLight(i.ws, normalize(i.n)) * (1 + _StationExposureBias) + KitEmission(i.uv.xy, i.uv.zw), i.fog), _BaseColor.a);
                InputData d = (InputData)0; d.positionWS = i.ws; d.positionCS = i.cs; d.normalWS = normalize(i.n);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.ws); d.shadowCoord = TransformWorldToShadowCoord(i.ws);
                d.fogCoord = i.fog; d.bakedGI = SAMPLE_GI(i.lm, i.sh, d.normalWS); d.shadowMask = half4(1,1,1,1);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                SurfaceData s = (SurfaceData)0; s.albedo = KitAlbedo(i.uv.xy, i.uv.zw, i.mk) * i.col; s.metallic = _Metallic; s.smoothness = _Smoothness;
                s.occlusion = 1; s.emission = KitEmission(i.uv.xy, i.uv.zw); s.alpha = _BaseColor.a;
                half4 c = UniversalFragmentPBR(d, s); c.rgb = MixFog(c.rgb, i.fog); return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 vert(A i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 c = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
                return ApplyShadowClamping(c);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct A { float4 p:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs:SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.cs = TransformObjectToHClip(i.p.xyz); return o; }
            half4 frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "Meta" Tags { "LightMode"="Meta" } Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MetaInput.hlsl"
            struct A { float4 p:POSITION; float2 uv:TEXCOORD0; float2 lm:TEXCOORD1; float2 uv2:TEXCOORD2; };
            struct V { float4 cs:SV_POSITION; float4 uv:TEXCOORD0; float2 mk:TEXCOORD1; };
            V vert(A i) { V o; o.mk = i.lm; o.cs = UnityMetaVertexPosition(i.p.xyz, i.lm, i.lm); o.uv = float4(TRANSFORM_TEX(i.uv, _BaseMap), i.uv2); return o; }
            half4 frag(V i) : SV_Target { UnityMetaInput m = (UnityMetaInput)0; m.Albedo = KitAlbedo(i.uv.xy, i.uv.zw, i.mk); m.Emission = KitEmission(i.uv.xy, i.uv.zw); return UnityMetaFragment(m); }
            ENDHLSL
        }
    }
}
