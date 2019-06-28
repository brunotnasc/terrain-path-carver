// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(TERRAIN_INPUT_INCLUDED)
    #define TERRAIN_INPUT_INCLUDED

    #if defined(UNITY_PROCEDURAL_INSTANCING_ENABLED)
        #define SETUP_INSTANCE_ID_IF_NEEDED
    #else
        #define SETUP_INSTANCE_ID_IF_NEEDED uint unity_InstanceID = 0;
    #endif

    #define SAMPLE_TEX2D_LOD(tex,coord) tex.SampleLevel (sampler##tex, (coord).xyz, (coord).w)
    #define SAMPLE_TEX2DARRAY_LOD(tex,coord) tex.SampleLevel (sampler##tex, (coord).xyz, (coord).w)

    #if UNITY_UV_STARTS_AT_TOP
        #define FIX_UV(uv) { (uv).y = 1 - (uv).y; }
    #else
        #define FIX_UV(uv) { }
    #endif

    #include "UnityCG.cginc"
    #include "VectorFeatures.cginc"
    #include "../Noise.cginc"

    ///////////////////////// STRUCTS //////////

    struct RenderDescriptor
    {
        float3 position;
        float3 scale;
        int lod;
        float padding;
    };

    ///////////////////////// VARIABLES //////////

    StructuredBuffer<RenderDescriptor> _NodeBuffer;

    UNITY_DECLARE_TEX2D(_HeightMap);
    UNITY_DECLARE_TEX2D(_NormalMap);
    UNITY_DECLARE_TEX2D(_DisplacementMap);

    float4 _HeightMap_ST, _NormalMap_ST, _DisplacementMap_ST;
    float4 _HeightMap_TexelSize, _NormalMap_TexelSize, _DisplacementMap_TexelSize;
    float3 _Emission;
    
    float3 _TerrainSize;
    float _TerrainNormalStrength;
    float _TerrainDisplacementStrength;

    #define DECLARE_TEXTURE_VARIABLES(texName) \
        UNITY_DECLARE_TEX2D(_##texName##Albedo); \
        UNITY_DECLARE_TEX2D(_##texName##Normal); \
        UNITY_DECLARE_TEX2D(_##texName##Smoothness); \
        UNITY_DECLARE_TEX2D(_##texName##Metallic); \
        UNITY_DECLARE_TEX2D(_##texName##Occlusion); \
        float4 _##texName##_ST; \
        float4 _##texName##_TexelSize; \
        float _##texName##_BumpScale; \
        float _##texName##_SmoothnessStrength; \
        float _##texName##_MetallicStrength; \
        float _##texName##_OcclusionStrength;

    /// Terrain Materials
    DECLARE_TEXTURE_VARIABLES(Road);
    DECLARE_TEXTURE_VARIABLES(Ground);
    DECLARE_TEXTURE_VARIABLES(Slope);
    DECLARE_TEXTURE_VARIABLES(Highland);

    #undef DECLARE_TEXTURE_VARIABLES

    /// Debug auxiliary variables
    float _DebugSwitch; // debug only (bool) should be 0 or 1
    float _DebugSlider; // debug only

    ///////////////////////// FUNCTIONS //////////

    float GetMetallic ()
    {
        return 1;
    }

    float GetSmoothness ()
    {
        return 0;
    }

    float3 GetEmission ()
    {
        return _Emission;
    }

    float GetOcclusion ()
    {
        return 1;
        //return lerp(1, UNITY_SAMPLE_TEX2D(_OcclusionMap, i.uv.xy).g, _OcclusionStrength);
    }

    float3 GetAlbedo (float2 uv)
    {
        float3 albedo = UNITY_SAMPLE_TEX2DARRAY(_GroundAlbedo, uv).rgb;
        return albedo;
    }

    float3 GetTangentSpaceNormal ()
    {
        float3 normal = float3(0, 0, 1);
        // #if defined(_NORMAL_MAP)
        //     normal = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_NormalMap, i.uv.xy), _BumpScale);
        // #endif
        // #if defined(_DETAIL_NORMAL_MAP)
        //     float3 detailNormal = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_DetailNormalMap, i.uv.zw), _DetailBumpScale);
        //     detailNormal = lerp(float3(0, 0, 1), detailNormal, GetDetailMask(i));
        //     normal = lerp(float3(0, 0, 1), normal, 1 - GetDetailMask(i));
        //     normal = BlendNormals(normal, detailNormal);
        // #endif
        return normal;
    }

    // float GetRoadDisplacement(float3 roadInfo, float terrainHeight)
    // {
        //     UNITY_BRANCH
        //     if(!_CarvingEnabled)
        //     {
            //         return 0;
        //     }

        //     /// Road Track Height
        //     float3 a = _BezierPoints[roadInfo.x];
        //     float3 b = _BezierPoints[roadInfo.x + 3];
        //     float3 pointOnLine = a + (roadInfo.y * (b - a));
        //     float2 roadTrackUV = pointOnLine.xz / _TerrainSize.xz;
        //     float roadTrackHeight = SAMPLE_TEX2D_LOD(_HeightMap, float4(roadTrackUV.xy, 0, 0)).r;

        //     /// Bezier Curve Height
        //     float bezierHeight = EvalCubicBezier(roadInfo.x, roadInfo.y).y / _TerrainSize.y;

        //     /// Road Track Height Difference
        //     float roadTrackDiffToBezier = (bezierHeight - roadTrackHeight);
        //     float bezierInfluence = pow(pow(_Carving, 10), abs(roadTrackDiffToBezier));

        //     float multiplier = pow(abs(roadTrackDiffToBezier) + 1, max(1, 10 * _LateralSmoothing));
        //     float contribution = GetRoadLevelingContribution(roadInfo.z, multiplier);

        //     /// Road Displacement
        //     float roadDisplacement = (roadTrackHeight - terrainHeight + roadTrackDiffToBezier * bezierInfluence) * contribution;
        //     return roadDisplacement;
    // }

    float GetDisplacement(float3 vertex, float2 heightmapUV, float2 offset)
    {
        float isSkirt = vertex.y < 0.0;

        UNITY_BRANCH
        if(isSkirt)
        {
            return 0;
        }

        /////////////// HEIGHT
        float height = SAMPLE_TEX2D_LOD(_HeightMap, float4(heightmapUV + offset, 0, 0)).r;

        /////////////// ROAD
        // float3 roadInfo, pointOnLine;
        // float roadDistance = GetRoadDistance(v.uv.xy + offset, roadInfo, pointOnLine);
        // float roadDisplacement = GetRoadDisplacement(roadInfo, height);

        // return (height + roadDisplacement) * _DisplacementStrength * 0.5;

        return height * 0.5;
    }

#endif