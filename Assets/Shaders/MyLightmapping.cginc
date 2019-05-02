// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(MY_LIGHTMAPPING_INCLUDED)
#define MY_LIGHTMAPPING_INCLUDED

#include "UnityPBSLighting.cginc"
#include "UnityMetaPass.cginc"

///////////////////////// STRUCTS //////////

struct VertexData
{
    float4 vertex : POSITION;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    float2 uv2 : TEXCOORD2;
};

struct Interpolators
{
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
};

struct FragmentOutput
{
    #if defined(DEFERRED_PASS)
        float4 gBuffer0 : SV_Target0;
        float4 gBuffer1 : SV_Target1;
        float4 gBuffer2 : SV_Target2;
        float4 gBuffer3 : SV_Target3;
    #else
        float4 color : SV_Target;
    #endif
};

///////////////////////// VARIABLES //////////

UNITY_DECLARE_TEX2D(_MainTex);
UNITY_DECLARE_TEX2D(_DetailTex);
UNITY_DECLARE_TEX2D(_DetailMask);
UNITY_DECLARE_TEX2D(_MetallicMap);
UNITY_DECLARE_TEX2D(_EmissionMap);
float4 _MainTex_ST, _DetailTex_ST;
float4 _Color;
float3 _Emission;
float _Metallic, _Smoothness;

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
    #if defined(_EMISSION_MAP)
        return UNITY_SAMPLE_TEX2D(_EmissionMap, i.uv.xy) * _Emission;
    #else
        return _Emission;
    #endif
}

float GetDetailMask(Interpolators i)
{
    #if defined(_DETAIL_MASK)
        return UNITY_SAMPLE_TEX2D(_DetailMask, i.uv.xy).a;
    #else
        return 1;
    #endif
}

float3 GetAlbedo (Interpolators i)
{
    float3 albedo = UNITY_SAMPLE_TEX2D(_MainTex, i.uv.xy).rgb * _Color.rgb;
    #if defined(_DETAIL_ALBEDO_MAP)
        float3 details = UNITY_SAMPLE_TEX2D(_DetailTex, i.uv.zw) * unity_ColorSpaceDouble;
        albedo = lerp(albedo, albedo * details, GetDetailMask(i));
    #endif
    return albedo;
}

/////////////////////////////////////////////////////////////
// Vertex Program
/////////////////////////////////////////////////////////////
Interpolators lightmappingVert (VertexData v)
{
    Interpolators i;
    i.pos = UnityMetaVertexPosition(v.vertex, v.uv1, v.uv2, unity_LightmapST, unity_DynamicLightmapST);
    i.uv.xy = TRANSFORM_TEX(v.uv, _MainTex);
    i.uv.zw = TRANSFORM_TEX(v.uv, _DetailTex);
    return i;
}

/////////////////////////////////////////////////////////////
// Fragment Program
/////////////////////////////////////////////////////////////
float4 lightmappingFrag (Interpolators i) : SV_Target
{
    UnityMetaInput surfaceData;
    surfaceData.Emission = GetEmission(i);
    float oneMinusReflectivity;
    surfaceData.Albedo = DiffuseAndSpecularFromMetallic(
        GetAlbedo(i), GetMetallic(i), 
        surfaceData.SpecularColor, oneMinusReflectivity);
    float roughness = SmoothnessToRoughness(GetSmoothness(i)) * 0.5;
    surfaceData.Albedo += surfaceData.SpecularColor * roughness;
    return UnityMetaFragment(surfaceData);
}

#endif