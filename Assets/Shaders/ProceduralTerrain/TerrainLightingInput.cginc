// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(TERRAIN_LIGHTING_INPUT_INCLUDED)
    #define TERRAIN_LIGHTING_INPUT_INCLUDED

    #include "UnityPBSLighting.cginc"
    #include "AutoLight.cginc"
    #include "TerrainInput.cginc"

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


    #if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
        #define SETUP_INSTANCE_ID_IF_NEEDED
    #else
        #define SETUP_INSTANCE_ID_IF_NEEDED uint unity_InstanceID = 0;
    #endif
    
    #if defined(_NORMAL_PER_FRAGMENT)
        #define BINORMAL_PER_FRAGMENT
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

    struct FragmentData
    {
        float3 albedo;
        float3 tangentSpaceNormal;
        float occlusion;
        float smoothness;
        float specular;
        float bump;
        float displacement;
    };

#endif