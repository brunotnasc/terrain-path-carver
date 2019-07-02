// // *************************************** //
// // Author: Bruno Torres do Nascimento
// // Date: 18 Jan 19
// // *************************************** //

#if !defined(MY_VECTOR_FEATURES_INCLUDED)
    #define MY_VECTOR_FEATURES_INCLUDED
    
    // //StructuredBuffer<float2> _PointsList;
    // //uint _PointsCount;
    // StructuredBuffer<float3> _BezierPoints;
    // uint _BezierPointsCount;

    // float2 _MinMax;


    // float _Carving;
    // float _LateralSmoothing;

    // float _CarvingEnabled;

    // float _Slider1, _Slider2, _Slider3; // Debug only

    // float3 EvalCubicBezier(float3 p0, float3 p1, float3 p2, float3 p3, float t)
    // {
    //     float c = (1 - t);
    //     return
    //     c * c * c * p0 + /// (1 - t)^3
    //     3 * t * c * c * p1 + /// 3t * (1 - t)^2
    //     3 * t * t * c * p2 + /// 3t^2 * (1 - t)
    //     t * t * t * p3;  /// t^3
    // }

    // float3 EvalCubicBezier(int index, float t)
    // {
    //     float3 p0 = _BezierPoints[index];
    //     float3 p1 = _BezierPoints[index + 1];
    //     float3 p2 = _BezierPoints[index + 2];
    //     float3 p3 = _BezierPoints[index + 3];
        
    //     return EvalCubicBezier(p0, p1, p2, p3, t);
    // }

    // float DistancePointToLineSegment(float2 a, float2 b, float2 p, out float t)
    // {
    //     float2 pa = p - a;
    //     float2 ba = b - a;
    //     t = saturate( dot(pa, ba) / dot(ba, ba) );
    //     return length( pa - ba * t );
    // }

    // float3 GetRoadInfo(float2 worldXZPos)
    // {
    //     float dist = 99999;
    //     float3 roadInfo = float3(-1, -1, dist);

    //     UNITY_BRANCH
    //     if(_BezierPointsCount > 3)
    //     {
    //         for(uint i = 0; i < (_BezierPointsCount - 1); i += 3)
    //         {
    //             float t;
    //             float d = DistancePointToLineSegment(_BezierPoints[i].xz, _BezierPoints[i + 3].xz, worldXZPos, t);
                
    //             if(d < dist)
    //             {
    //                 dist = d;
    //                 roadInfo = float3(i, t, d);
    //             }
    //         }
    //     }

    //     return roadInfo;
    // }

    // float2 GetRoadUV(float2 uv, float3 roadInfo)
    // {
    //     float2 a = _BezierPoints[roadInfo.x].xz;
    //     float2 b = _BezierPoints[roadInfo.x + 3].xz;
    //     float2 c = uv * _TerrainSize.xz;
    //     float2 ba = b - a;
    //     float2 ca = c - a;
    //     float side = sign(ba.x * ca.y - ba.y * ca.x);

    //     float roadUVx = frac(length(ba) * roadInfo.y / 8);
    //     float roadUVy = (((roadInfo.z * side) / _RoadTransition.x) + 1) * 0.5;
        
    //     return float2(roadUVx, roadUVy);
    // }

    // float GetRoadDistance(float2 uv, out float3 roadInfo, out float3 pointOnLine)
    // {
    //     UNITY_BRANCH
    //     if(_BezierPointsCount < 4)
    //     {
    //         roadInfo = float3(-1, -1, 99999);
    //         pointOnLine = float3(-1, -1, -1);
    //         return 99999;
    //     }

    //     float2 worldXZPos = uv.xy * _TerrainSize.xz;
    //     roadInfo = GetRoadInfo(worldXZPos);

    //     float3 a = _BezierPoints[roadInfo.x];
    //     float3 b = _BezierPoints[roadInfo.x + 3];
    //     pointOnLine = a + (roadInfo.y * (b - a));
        
    //     //pointOnLine = EvalCubicBezier(roadInfo.x, roadInfo.y);
    //     //float roadDistance = distance(pointOnLine.xz, worldXZPos);
    //     //return roadDistance;

    //     return roadInfo.z;
    // }

    // float GetRoadTextureContribution(float roadDistance)
    // {
    //     return smoothstep(_RoadTransition.x + _RoadTransition.y, _RoadTransition.x, roadDistance);
    // }

    // float GetRoadLevelingContribution(float roadDistance, float smoothMultiplier)
    // {
    //     return smoothstep(
    //         _RoadTransition.x + _RoadTransition.y + _RoadTransition.z + _RoadTransition.w * smoothMultiplier, 
    //         _RoadTransition.x + _RoadTransition.y + _RoadTransition.z, 
    //         roadDistance);
    // }

#endif