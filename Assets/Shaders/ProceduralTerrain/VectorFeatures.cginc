// // *************************************** //
// // Author: Bruno Torres do Nascimento
// // Date: 18 Jan 19
// // *************************************** //

// #if !defined(MY_VECTOR_FEATURES_INCLUDED)
//     #define MY_VECTOR_FEATURES_INCLUDED

//     const float Tolerance = 1e-05;

//     //StructuredBuffer<float2> _PointsList;
//     //uint _PointsCount;
//     StructuredBuffer<float3> _BezierPoints;
//     uint _BezierPointsCount;

//     float2 _MinMax;

//     float3 _TerrainSize;
//     float4 _RoadTransition;

//     float _Carving;
//     float _LateralSmoothing;

//     float _CarvingEnabled;

//     float _Slider1, _Slider2, _Slider3; // Debug only

//     float3 EvalCubicBezier(float3 p0, float3 p1, float3 p2, float3 p3, float t)
//     {
//         float c = (1 - t);
//         return
//         c * c * c * p0 + /// (1 - t)^3
//         3 * t * c * c * p1 + /// 3t * (1 - t)^2
//         3 * t * t * c * p2 + /// 3t^2 * (1 - t)
//         t * t * t * p3;  /// t^3
//     }

//     float3 EvalCubicBezier(int index, float t)
//     {
//         float3 p0 = _BezierPoints[index];
//         float3 p1 = _BezierPoints[index + 1];
//         float3 p2 = _BezierPoints[index + 2];
//         float3 p3 = _BezierPoints[index + 3];
        
//         return EvalCubicBezier(p0, p1, p2, p3, t);
//     }

//     float DistancePointToLineSegment(float2 a, float2 b, float2 p, out float t)
//     {
//         float2 pa = p - a;
//         float2 ba = b - a;
//         t = saturate( dot(pa, ba) / dot(ba, ba) );
//         return length( pa - ba * t );
//     }

//     float3 GetRoadInfo(float2 worldXZPos)
//     {
//         float dist = 99999;
//         float3 roadInfo = float3(-1, -1, dist);

//         UNITY_BRANCH
//         if(_BezierPointsCount > 3)
//         {
//             for(uint i = 0; i < (_BezierPointsCount - 1); i += 3)
//             {
//                 float t;
//                 float d = DistancePointToLineSegment(_BezierPoints[i].xz, _BezierPoints[i + 3].xz, worldXZPos, t);
                
//                 if(d < dist)
//                 {
//                     dist = d;
//                     roadInfo = float3(i, t, d);
//                 }
//             }
//         }

//         return roadInfo;
//     }

//     float2 GetRoadUV(float2 uv, float3 roadInfo)
//     {
//         float2 a = _BezierPoints[roadInfo.x].xz;
//         float2 b = _BezierPoints[roadInfo.x + 3].xz;
//         float2 c = uv * _TerrainSize.xz;
//         float2 ba = b - a;
//         float2 ca = c - a;
//         float side = sign(ba.x * ca.y - ba.y * ca.x);

//         float roadUVx = frac(length(ba) * roadInfo.y / 8);
//         float roadUVy = (((roadInfo.z * side) / _RoadTransition.x) + 1) * 0.5;
        
//         return float2(roadUVx, roadUVy);
//     }

//     float GetRoadDistance(float2 uv, out float3 roadInfo, out float3 pointOnLine)
//     {
//         UNITY_BRANCH
//         if(_BezierPointsCount < 4)
//         {
//             roadInfo = float3(-1, -1, 99999);
//             pointOnLine = float3(-1, -1, -1);
//             return 99999;
//         }

//         float2 worldXZPos = uv.xy * _TerrainSize.xz;
//         roadInfo = GetRoadInfo(worldXZPos);

//         float3 a = _BezierPoints[roadInfo.x];
//         float3 b = _BezierPoints[roadInfo.x + 3];
//         pointOnLine = a + (roadInfo.y * (b - a));
        
//         //pointOnLine = EvalCubicBezier(roadInfo.x, roadInfo.y);
//         //float roadDistance = distance(pointOnLine.xz, worldXZPos);
//         //return roadDistance;

//         return roadInfo.z;
//     }

//     float GetRoadTextureContribution(float roadDistance)
//     {
//         return smoothstep(_RoadTransition.x + _RoadTransition.y, _RoadTransition.x, roadDistance);
//     }

//     float GetRoadLevelingContribution(float roadDistance, float smoothMultiplier)
//     {
//         return smoothstep(
//             _RoadTransition.x + _RoadTransition.y + _RoadTransition.z + _RoadTransition.w * smoothMultiplier, 
//             _RoadTransition.x + _RoadTransition.y + _RoadTransition.z, 
//             roadDistance);
//     }

//     float GetRoadDisplacement(float3 roadInfo, float terrainHeight)
//     {
//         UNITY_BRANCH
//         if(!_CarvingEnabled)
//         {
//             return 0;
//         }

//         /// Road Track Height
//         float3 a = _BezierPoints[roadInfo.x];
//         float3 b = _BezierPoints[roadInfo.x + 3];
//         float3 pointOnLine = a + (roadInfo.y * (b - a));
//         float2 roadTrackUV = pointOnLine.xz / _TerrainSize.xz;
//         float roadTrackHeight = SAMPLE_TEX2D_LOD(_HeightMap, float4(roadTrackUV.xy, 0, 0)).r;

//         /// Bezier Curve Height
//         float bezierHeight = EvalCubicBezier(roadInfo.x, roadInfo.y).y / _TerrainSize.y;

//         /// Road Track Height Difference
//         float roadTrackDiffToBezier = (bezierHeight - roadTrackHeight);
//         float bezierInfluence = pow(pow(_Carving, 10), abs(roadTrackDiffToBezier));

//         float multiplier = pow(abs(roadTrackDiffToBezier) + 1, max(1, 10 * _LateralSmoothing));
//         float contribution = GetRoadLevelingContribution(roadInfo.z, multiplier);

//         /// Road Displacement
//         float roadDisplacement = (roadTrackHeight - terrainHeight + roadTrackDiffToBezier * bezierInfluence) * contribution;
//         return roadDisplacement;
//     }

//     float GetDisplacement(VertexData v, float2 heightmapUV, float2 offset)
//     {
//         float isSkirt = v.vertex.y < 0.0;

//         UNITY_BRANCH
//         if(isSkirt)
//         {
//             return 0;
//         }

//         /////////////// HEIGHT
//         float height = SAMPLE_TEX2D_LOD(_HeightMap, float4(heightmapUV + offset, 0, 0)).r;

//         /////////////// ROAD
//         // float3 roadInfo, pointOnLine;
//         // float roadDistance = GetRoadDistance(v.uv.xy + offset, roadInfo, pointOnLine);
//         // float roadDisplacement = GetRoadDisplacement(roadInfo, height);

//         // return (height + roadDisplacement) * _DisplacementStrength * 0.5;

//         return height * 0.5;
//     }

// #endif