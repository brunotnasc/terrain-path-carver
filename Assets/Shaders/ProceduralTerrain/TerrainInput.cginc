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

    #if defined(_CONTOUR_1) || defined(_CONTOUR_10) || defined(_CONTOUR_100) || defined(_CONTOUR_1000) || defined(_CONTOUR_1_10_100_1000)
        #define CONTOUR_LINE_ON
    #endif

    #define SAMPLE_TEX2D_LOD(tex,coord) tex.SampleLevel (sampler##tex, (coord).xyz, (coord).w)
    #define SAMPLE_TEX2DARRAY_LOD(tex,coord) tex.SampleLevel (sampler##tex, (coord).xyz, (coord).w)
    #define TRANSFORM_TEX_TERRAIN(uv, texname) ((uv).xy * _TerrainSize.xz * _##texname##Albedo_ST.xy + _##texname##Albedo_ST.zw)
    #define GET_TEXTURE_VALUE(texUV, texName, texType, texSuffix, contribName) \
        (UNITY_SAMPLE_TEX2D_SAMPLER(_##texName##texType, _##texName##Albedo, TRANSFORM_TEX_TERRAIN(texUV, texName)) * _##texName##texSuffix * contrib.contribName)

    #if UNITY_UV_STARTS_AT_TOP
        #define FIX_UV(uv) { (uv).y = 1 - (uv).y; }
    #else
        #define FIX_UV(uv) { }
    #endif

    #include "UnityPBSLighting.cginc"
    #include "AutoLight.cginc"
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

    struct TexContrib
    {
        float road;
        float ground;
        float slope;
        float highland;
    };

    ///////////////////////// VARIABLES //////////

    StructuredBuffer<RenderDescriptor> _NodeBuffer;

    UNITY_DECLARE_TEX2D(_HeightMap);
    Texture2D _NormalMap;
    Texture2D _DisplacementMap;
    
    float4 _HeightMap_ST, _HeightMap_TexelSize;
    float4 _NormalMap_ST, _NormalMap_TexelSize;
    float4 _DisplacementMap_ST, _DisplacementMap_TexelSize;

    float _HeightStrength;
    float _NormalStrength;
    float _DisplacementStrength;
    float _NormalSampleDistance;

    float3 _Emission;

    float3 _TerrainSize;

    #define DECLARE_TEXTURE_VARIABLES(texName) \
    UNITY_DECLARE_TEX2D(_##texName##Albedo); \
    UNITY_DECLARE_TEX2D(_##texName##Normals); \
    Texture2D _##texName##Smoothness; \
    Texture2D _##texName##Metallic; \
    Texture2D  _##texName##Occlusion; \
    float4 _##texName##Albedo_ST; \
    float4 _##texName##Albedo_TexelSize; \
    float3 _##texName##Tint; \
    float _##texName##BumpScale; \
    float _##texName##SmoothStr; \
    float _##texName##MetalStr; \
    float _##texName##OcclusStr; \
    float4 _##texName##Transition;

    // UNITY_DECLARE_TEX2D(_##texName##Smoothness); \
    // UNITY_DECLARE_TEX2D(_##texName##Metallic); \
    // UNITY_DECLARE_TEX2D(_##texName##Occlusion); \

    /// Terrain Materials
    DECLARE_TEXTURE_VARIABLES(Road);
    DECLARE_TEXTURE_VARIABLES(Ground);
    DECLARE_TEXTURE_VARIABLES(Slope);
    DECLARE_TEXTURE_VARIABLES(Highland);

    #undef DECLARE_TEXTURE_VARIABLES

    /// Triplanar Mapping
    // float _BlendOffset;
    // float _BlendExponent;
    // float _BlendHeightStrength;

    /// Debug auxiliary variables
    float _DebugSwitch;
    float _DebugSlider1;
    float _DebugSlider2;
    float _DebugSlider3;

    /// Contour Lines
    float _ContourFade; // (bool) should be 0 or 1
    float _ContourFadeDistance;
    float _ContourThickness;
    float4 _ContourColor1m     = float4(1, 1, 1, 1);
    float4 _ContourColor10m    = float4(1, 1, 1, 1);
    float4 _ContourColor100m   = float4(1, 1, 1, 1);
    float4 _ContourColor1000m  = float4(1, 1, 1, 1);

    ///////////////////////// FUNCTIONS //////////

    void ApplyCountourLines(float3 worldPos, inout float3 albedo)
    {
        //const float epsilon = 1e-6; // Prevent division by zero
        float df = fwidth(worldPos.y);
        float viewDistance = length(_WorldSpaceCameraPos - worldPos.xyz);
        float4 lineColor = float4(0, 0, 0, 0);

        #define CONTOUR_STRENGTH(height, spacing, atten) \
        smoothstep(1 - df * _ContourThickness / (spacing) * (atten), 1, abs(frac((height) / (spacing)) - 0.5) * 2)

        #define APPLY_CONTOUR(spacing) { \
            float attenuation = max(!_ContourFade, (1 - smoothstep(_ContourFadeDistance * 0.25, _ContourFadeDistance * (1 + 2 * log10(spacing)), viewDistance))); \
            float str = CONTOUR_STRENGTH(worldPos.y, (spacing), attenuation) * _ContourColor##spacing##m.a * attenuation; \
            lineColor.xyz += !lineColor.a * str * _ContourColor##spacing##m.xyz; \
        lineColor.a += str; }

        #if defined(_CONTOUR_1_10_100_1000) || defined(_CONTOUR_1000)
            APPLY_CONTOUR(1000);
        #endif
        #if defined(_CONTOUR_1_10_100_1000) || defined(_CONTOUR_100)
            APPLY_CONTOUR(100);
        #endif
        #if defined(_CONTOUR_1_10_100_1000) || defined(_CONTOUR_10)
            APPLY_CONTOUR(10);
        #endif
        #if defined(_CONTOUR_1_10_100_1000) || defined(_CONTOUR_1)
            APPLY_CONTOUR(1);
        #endif

        #undef APPLY_CONTOUR
        #undef CONTOUR_STRENGTH

        albedo.xyz = lerp(albedo, lineColor.xyz, lineColor.a);
    }

    ///////////////////////// FUNCTIONS //////////

    float3 GetEmission ()
    {
        return _Emission;
    }

    float GetMetallic (float2 uv, TexContrib contrib)
    {
        float metallic = 0;
        metallic += GET_TEXTURE_VALUE(uv, Road, Metallic, MetalStr, road);
        metallic += GET_TEXTURE_VALUE(uv, Slope, Metallic, MetalStr, slope);
        metallic += GET_TEXTURE_VALUE(uv, Highland, Metallic, MetalStr, highland);
        metallic += GET_TEXTURE_VALUE(uv, Ground, Metallic, MetalStr, ground);
        return metallic;
    }

    float GetSmoothness (float2 uv, TexContrib contrib)
    {
        float smoothness = 0;
        smoothness += GET_TEXTURE_VALUE(uv, Road, Smoothness, SmoothStr, road);
        smoothness += GET_TEXTURE_VALUE(uv, Slope, Smoothness, SmoothStr, slope);
        smoothness += GET_TEXTURE_VALUE(uv, Highland, Smoothness, SmoothStr, highland);
        smoothness += GET_TEXTURE_VALUE(uv, Ground, Smoothness, SmoothStr, ground);
        return smoothness;
    }

    float GetOcclusion (float2 uv, TexContrib contrib)
    {
        float occlusion = 1;
        occlusion -= GET_TEXTURE_VALUE(uv, Road, Occlusion, OcclusStr, road);
        occlusion -= GET_TEXTURE_VALUE(uv, Slope, Occlusion, OcclusStr, slope);
        occlusion -= GET_TEXTURE_VALUE(uv, Highland, Occlusion, OcclusStr, highland);
        occlusion -= GET_TEXTURE_VALUE(uv, Ground, Occlusion, OcclusStr, ground);
        return occlusion;
    }

    float3 GetAlbedo (float2 uv, TexContrib contrib)
    {
        float3 albedo = float3(0, 0, 0);
        albedo += GET_TEXTURE_VALUE(uv, Road, Albedo, Tint, road);
        albedo += GET_TEXTURE_VALUE(uv, Slope, Albedo, Tint, slope);
        albedo += GET_TEXTURE_VALUE(uv, Highland, Albedo, Tint, highland);
        albedo += GET_TEXTURE_VALUE(uv, Ground, Albedo, Tint, ground);
        return albedo;
    }

    float3 GetTangentSpaceNormal (float2 uv, TexContrib contrib)
    {        
        float3 road = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_RoadNormals, TRANSFORM_TEX_TERRAIN(uv, Road)), _RoadBumpScale * contrib.road);
        float3 slope = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_SlopeNormals, TRANSFORM_TEX_TERRAIN(uv, Slope)), _SlopeBumpScale * contrib.slope);
        float3 highland = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_HighlandNormals, TRANSFORM_TEX_TERRAIN(uv, Highland)), _HighlandBumpScale * contrib.highland);
        float3 ground = UnpackScaleNormal(UNITY_SAMPLE_TEX2D(_GroundNormals, TRANSFORM_TEX_TERRAIN(uv, Ground)), _GroundBumpScale * contrib.ground);
        return BlendNormals(road, BlendNormals(slope, BlendNormals(highland, ground)));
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

    float GetHeight(float2 uv, float2 offset)
    {
        float4 heightmapUV = float4(uv + offset, 0, 0);

        // if(heightmapUV.x < 0 || heightmapUV.x > 1 || heightmapUV.y < 0 || heightmapUV.y > 1)
        //     return 0;
        // else
            return SAMPLE_TEX2D_LOD(_HeightMap, float4(uv + offset, 0, 0)).r * _HeightStrength;
    }

    float GetDisplacement(float3 vertex, float2 heightmapUV, float2 offset)
    {
        float isSkirt = vertex.y < 0.0;

        UNITY_BRANCH
        if(isSkirt)
        {
            return 0;
        }

        /////////////// HEIGHT
        float height = GetHeight(heightmapUV, offset);

        /////////////// ROAD
        // float3 roadInfo, pointOnLine;
        // float roadDistance = GetRoadDistance(v.uv.xy + offset, roadInfo, pointOnLine);
        // float roadDisplacement = GetRoadDisplacement(roadInfo, height);

        // return (height + roadDisplacement) * _DisplacementStrength * 0.5;

        return height * 0.5;
    }

#endif