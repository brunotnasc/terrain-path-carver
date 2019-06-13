// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(MY_LIGHTING_INPUT_INCLUDED)
#define MY_LIGHTING_INPUT_INCLUDED

#include "UnityPBSLighting.cginc"
#include "AutoLight.cginc"
#include "Noise.cginc"

#define TESSELLATION_TANGENT 1
#define TESSELLATION_UV1 1
#define TESSELLATION_UV2 1

#if defined(_PARALLAX_MAP) && defined(VERTEX_DISPLACEMENT_INSTEAD_OF_PARALLAX)
    #undef _PARALLAX_MAP
    #define VERTEX_DISPLACEMENT 1
    #define _DisplacementMap _ParallaxMap
    #define _DisplacementMap_TexelSize _ParallaxMap_TexelSize
    #define _DisplacementStrength _ParallaxStrength
#endif

#if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    #if !defined(FOG_DISTANCE)
        #define FOG_DEPTH 1
    #endif
    #define FOG_ON 1
#endif

#if !defined(LIGHTMAP_ON) && defined(SHADOWS_SCREEN)
    #if defined(SHADOWS_SHADOWMASK) && !defined(UNITY_NO_SCREENSPACE_SHADOWS)
        //#define ADDITIONAL_MASKED_DIRECTIONAL_SHADOWS 1
    #endif
#endif

#if defined(LIGHTMAP_ON) && defined(SHADOWS_SCREEN)
    #if defined(LIGHTMAP_SHADOW_MIXING) && !defined(SHADOWS_SHADOWMASK)
        #define SUBTRACTIVE_LIGHTING 1
    #endif
#endif

///////////////////////// STRUCTS //////////

struct VertexData
{
    UNITY_VERTEX_INPUT_INSTANCE_ID
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    float2 uv2 : TEXCOORD2;
};

struct InterpolatorsVertex
{
    UNITY_VERTEX_INPUT_INSTANCE_ID
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float3 normal : TEXCOORD1;
    #if defined(BINORMAL_PER_FRAGMENT)
        float4 tangent : TEXCOORD2;
    #else
        float3 tangent : TEXCOORD2;
        float3 binormal : TEXCOORD3;
    #endif

    #if FOG_DEPTH
        float4 worldPos: TEXCOORD4;
    #else
        float3 worldPos: TEXCOORD4;
    #endif

    UNITY_SHADOW_COORDS(5)

    #if defined(VERTEXLIGHT_ON)
        float3 vertexLightColor : TEXCOORD6;
    #endif

    #if defined(LIGHTMAP_ON) || ADDITIONAL_MASKED_DIRECTIONAL_SHADOWS
        float2 lightmapUV : TEXCOORD6;
    #endif

    #if defined(DYNAMICLIGHTMAP_ON)
        float2 dynamicLightmapUV : TEXCOORD7;
    #endif

    #if defined(_PARALLAX_MAP)
        float3 tangentViewDir : TEXCOORD8;
    #endif
};

struct Interpolators
{
    UNITY_VERTEX_INPUT_INSTANCE_ID
    #if defined(LOD_FADE_CROSSFADE)
        UNITY_VPOS_TYPE vpos : VPOS;
    #else
        float4 pos : SV_POSITION;
    #endif

    float4 uv : TEXCOORD0;
    float3 normal : TEXCOORD1;
    #if defined(BINORMAL_PER_FRAGMENT)
        float4 tangent : TEXCOORD2;
    #else
        float3 tangent : TEXCOORD2;
        float3 binormal : TEXCOORD3;
    #endif

    #if FOG_DEPTH
        float4 worldPos: TEXCOORD4;
    #else
        float3 worldPos: TEXCOORD4;
    #endif

    UNITY_SHADOW_COORDS(5)

    #if defined(VERTEXLIGHT_ON)
        float3 vertexLightColor : TEXCOORD6;
    #endif

    #if defined(LIGHTMAP_ON) || ADDITIONAL_MASKED_DIRECTIONAL_SHADOWS
        float2 lightmapUV : TEXCOORD6;
    #endif

    #if defined(DYNAMICLIGHTMAP_ON)
        float2 dynamicLightmapUV : TEXCOORD7;
    #endif

    #if defined(_PARALLAX_MAP)
        float3 tangentViewDir : TEXCOORD8;
    #endif

    #if defined(CUSTOM_GEOMETRY_INTERPOLATORS)
        CUSTOM_GEOMETRY_INTERPOLATORS
    #endif
};

struct FragmentOutput
{
    #if defined(DEFERRED_PASS)
        float4 gBuffer0 : SV_Target0;
        float4 gBuffer1 : SV_Target1;
        float4 gBuffer2 : SV_Target2;
        float4 gBuffer3 : SV_Target3;

        #if defined(SHADOWS_SHADOWMASK) && (UNITY_ALLOWED_MRT_COUNT > 4)
            float4 gBuffer4 : SV_Target4;
        #endif
    #else
        float4 color : SV_Target;
    #endif
};

///////////////////////// VARIABLES //////////

#define SAMPLE_TEX2D_LOD(tex,coord) tex.SampleLevel (sampler##tex, (coord).xyz, (coord).w)

UNITY_DECLARE_TEX2D(_MainTex);
UNITY_DECLARE_TEX2D(_NormalMap);
UNITY_DECLARE_TEX2D(_DetailTex);
UNITY_DECLARE_TEX2D(_DetailNormalMap);
UNITY_DECLARE_TEX2D(_MetallicMap);
UNITY_DECLARE_TEX2D(_EmissionMap);
UNITY_DECLARE_TEX2D(_ParallaxMap);
UNITY_DECLARE_TEX2D(_OcclusionMap);
UNITY_DECLARE_TEX2D(_DetailMask);

UNITY_DECLARE_TEX2D(_SecondaryTex);
UNITY_DECLARE_TEX2D(_NormalMap2);
float _BumpScale2;
float3 _Transition2;

UNITY_DECLARE_TEX2D(_RoadTex);
UNITY_DECLARE_TEX2D(_RoadNormal);
float _BumpScaleRoad;
float3 _RoadTransition;

float4 _MainTex_ST, _DetailTex_ST, _ParallaxMap_ST;
float4 _MainTex_TexelSize, _ParallaxMap_TexelSize;
float3 _Emission;
float _BumpScale, _DetailBumpScale, _TerrainNormal;
float _Metallic, _Smoothness, _ParallaxStrength, _OcclusionStrength, _Cutoff;

UNITY_INSTANCING_BUFFER_START(InstanceProperties)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Color)
UNITY_INSTANCING_BUFFER_END(InstanceProperties)

float _Slider1, _Slider2, _Slider3; // Debug only

#include "MyVectorFeatures.cginc"

///////////////////////// FUNCTIONS //////////

float GetMetallic (Interpolators i)
{
    #if defined(_METALLIC_MAP)
        return UNITY_SAMPLE_TEX2D(_MetallicMap, i.uv.xy).r;
    #else
        return _Metallic;
    #endif
}

float GetSmoothness (Interpolators i)
{
    float smoothness = 1;
    #if defined(_SMOOTHNESS_ALBEDO)
        smoothness = UNITY_SAMPLE_TEX2D(_MainTex, i.uv.xy).a;
    #elif defined(_SMOOTHNESS_METALLIC) && defined(_METALLIC_MAP)
        smoothness = UNITY_SAMPLE_TEX2D(_MetallicMap, i.uv.xy).a * _Smoothness;
    #endif
    return smoothness * _Smoothness;
}

float3 GetEmission (Interpolators i)
{
    #if defined(FORWARD_BASE_PASS) || defined(DEFERRED_PASS)
        #if defined(_EMISSION_MAP)
            return UNITY_SAMPLE_TEX2D(_EmissionMap, i.uv.xy) * _Emission;
        #else
            return _Emission;
        #endif
    #else
        return 0;
    #endif
}

float GetOcclusion(Interpolators i)
{
    #if defined(_OCCLUSION_MAP)
        return lerp(1, UNITY_SAMPLE_TEX2D(_OcclusionMap, i.uv.xy).g, _OcclusionStrength);
    #else
        return 1;
    #endif
}

float GetDetailMask(Interpolators i)
{
    //return saturate(pow(fbm(i.worldPos.xz / 1024), 3));

    return smoothstep(_Slider1, _Slider2, pow(UNITY_SAMPLE_TEX2D(_DisplacementMap, i.worldPos.xz / _MainTex_ST.xy).g, 2));

    #if defined(_DETAIL_MASK)
        return UNITY_SAMPLE_TEX2D(_DetailMask, i.uv.xy).a;
    #else
        return 1;
    #endif
}

float3 GetAlbedo (Interpolators i)
{
    float3 albedo = UNITY_SAMPLE_TEX2D(_MainTex, i.uv.xy).rgb * UNITY_ACCESS_INSTANCED_PROP(InstanceProperties, _Color).rgb;
    #if defined(_DETAIL_ALBEDO_MAP)
        float3 details = UNITY_SAMPLE_TEX2D(_DetailTex, i.uv.zw) * unity_ColorSpaceDouble;
        albedo = lerp(albedo, details, GetDetailMask(i));
    #endif
    return albedo;
}

float GetAlpha (Interpolators i)
{
    float alpha = UNITY_ACCESS_INSTANCED_PROP(InstanceProperties, _Color).a;
    #if !defined(_SMOOTHNESS_ALBEDO)
        alpha *= UNITY_SAMPLE_TEX2D(_MainTex, i.uv.xy).a;
    #endif
    return alpha;
}

float GetParallaxHeight (float2 uv)
{
    return UNITY_SAMPLE_TEX2D(_ParallaxMap, uv).g;
}

float3 GetTangentSpaceNormal (Interpolators i)
{
    float3 normal = float3(0, 0, 1);
    #if defined(_NORMAL_MAP)
        normal = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_NormalMap, i.uv.xy), _BumpScale);
    #endif
    #if defined(_DETAIL_NORMAL_MAP)
        float3 detailNormal = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_DetailNormalMap, i.uv.zw), _DetailBumpScale);
        detailNormal = lerp(float3(0, 0, 1), detailNormal, GetDetailMask(i));
        normal = lerp(float3(0, 0, 1), normal, 1 - GetDetailMask(i));
        normal = BlendNormals(normal, detailNormal);
    #endif
    return normal;
}

#endif