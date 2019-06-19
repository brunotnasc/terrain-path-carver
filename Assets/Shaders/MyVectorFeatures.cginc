// *************************************** //
// Author: Bruno Torres do Nascimento
// Date: 18 Jan 19
// *************************************** //

#if !defined(MY_VECTOR_FEATURES_INCLUDED)
    #define MY_VECTOR_FEATURES_INCLUDED

    const float Tolerance = 1e-05;

    //StructuredBuffer<float2> _PointsList;
    uint _PointsCount;
    StructuredBuffer<float3> _BezierPoints;
    uint _BezierPointsCount;

    float2 _MinMax;

    float3 _TerrainSize;
    float4 _RoadTransition;

    float _Slider1, _Slider2, _Slider3; // Debug only

    float3 EvalCubicBezier(float3 p0, float3 p1, float3 p2, float3 p3, float t)
    {
        float c = (1 - t);
        return
        c * c * c * p0 + /// (1 - t)^3
        3 * t * c * c * p1 + /// 3t * (1 - t)^2
        3 * t * t * c * p2 + /// 3t^2 * (1 - t)
        t * t * t * p3;  /// t^3
    }

    float3 EvalCubicBezier(int index, float t)
    {
        index *= 3;

        float3 p0 = _BezierPoints[index];
        float3 p1 = _BezierPoints[index + 1];
        float3 p2 = _BezierPoints[index + 2];
        float3 p3 = _BezierPoints[index + 3];
        
        return EvalCubicBezier(p0, p1, p2, p3, t);
    }

    float DistancePointToLineSegment(float2 a, float2 b, float2 p, out float t)
    {
        float2 pa = p - a;
        float2 ba = b - a;
        t = saturate( dot(pa, ba) / dot(ba, ba) );
        return length( pa - ba * t );
    }

    float3 GetRoadInfo(float2 worldXZPos)
    {
        float dist = 99999;
        float3 roadInfo = float3(-1, -1, dist);

        UNITY_BRANCH
        if(_PointsCount > 1)
        {
            for(uint i = 0; i < (_PointsCount - 1); i++)
            {
                float t;
                float d = DistancePointToLineSegment(_BezierPoints[i*3].xz, _BezierPoints[(i+1)*3].xz, worldXZPos, t);
                
                if(d < dist)
                {
                    dist = d;
                    roadInfo = float3(i, t, d);
                }
            }
        }

        return roadInfo;
    }

    float2 GetRoadUV(Interpolators i, float3 roadInfo)
    {
        float2 a = _BezierPoints[roadInfo.x*3].xz;
        float2 b = _BezierPoints[(roadInfo.x+1)*3].xz;
        float2 c = i.uv.xy * _TerrainSize.xz;
        float2 ba = b - a;
        float2 ca = c - a;
        float side = sign(ba.x * ca.y - ba.y * ca.x);

        float roadUVx = frac(length(ba) * roadInfo.y / _RoadTransition.z);
        float roadUVy = (((roadInfo.z * side) / _RoadTransition.x) + 1) * 0.5;
        
        return float2(roadUVx, roadUVy);
    }

    float GetRoadDistance(float2 worldXZPos, out float3 roadInfo, out float3 curvePoint)
    {
        UNITY_BRANCH
        if(_PointsCount < 2)
        {
            roadInfo = float3(-1, -1, 99999);
            curvePoint = float3(-1, -1, -1);
            return 99999;
        }

        //float2 worldXZPos = uv.xy * _TerrainSize.xz;
        roadInfo = GetRoadInfo(worldXZPos);
        curvePoint = EvalCubicBezier(roadInfo.x, roadInfo.y);
        float roadDistance = distance(curvePoint.xz, worldXZPos);
        return roadDistance;
    }

    float GetRoadTextureContribution(float roadDistance)
    {
        return smoothstep(_RoadTransition.x + _RoadTransition.y, _RoadTransition.x, roadDistance);
    }

    float GetRoadLevelingContribution(float roadDistance)
    {
        return smoothstep(_RoadTransition.x + _RoadTransition.y + _RoadTransition.w, _RoadTransition.x, roadDistance);
    }

    float GetRoadDisplacement(float roadDistance, float2 roadTrackPoint, float terrainHeight)
    {
        // float2 a = _BezierPoints[roadInfo.x*3].xz;
        // float2 b = _BezierPoints[(roadInfo.x+1)*3].xz;
        // float2 ba = b - a;
        //float2 roadTrackPoint = a + ba * roadInfo.y;

        float2 roadTrackUV = roadTrackPoint / _TerrainSize.xz;
        float roadTrackHeight = SAMPLE_TEX2D_LOD(_DisplacementMap, float4(roadTrackUV.xy, 0, 0)).r;
        float roadDisplacement = ((roadTrackHeight - terrainHeight) * GetRoadLevelingContribution(roadDistance));

        return roadDisplacement;
    }

    float GetDisplacement(VertexData v, float2 posXZOffset)
    {
        float isSkirt = frac(v.uv.x) == 0.0 || frac(v.uv.y) == 0.0;

        UNITY_BRANCH
        if(isSkirt)
        {
            return 0;
        }

        /////////////// HEIGHT
        float height = SAMPLE_TEX2D_LOD(_DisplacementMap, float4(v.uv.xy + posXZOffset, 0, 0)).r;

        /////////////// ROAD
        float3 roadInfo, curvePoint;
        float roadDistance = GetRoadDistance(mul(unity_ObjectToWorld, v.vertex).xz + posXZOffset, roadInfo, curvePoint);
        float roadDisplacement = GetRoadDisplacement(roadDistance, curvePoint.xz, height);

        return (height + roadDisplacement) * _DisplacementStrength;
    }

#endif