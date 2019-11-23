// // *************************************** //
// // Author: Bruno Torres do Nascimento
// // Date: 18 Jan 19
// // *************************************** //

#if !defined(MY_VECTOR_FEATURES_INCLUDED)
    #define MY_VECTOR_FEATURES_INCLUDED
    
    StructuredBuffer<float3> _BezierPoints;
    uint _BezierPointsCount;

    StructuredBuffer<float4> _BezierLUTPoints;
    uint _BezierLUTPointsCount;

    StructuredBuffer<int2> _BezierLUTHash;
    uint _BezierLUTHashDim;

    StructuredBuffer<int> _BezierLUTIndices;
    uint _BezierLUTIndicesCount;

    uint _PatchLUTSize;
    uint _RefinementSteps;

    //float2 _MinMaxPointsHeight;
    
    float4 _CarvingTransition;
    float _Carving;
    float _LateralSmoothing;
    float _CarvingEnabled;

    ////////////////////////////////////////////////////////////////////////

    float DistancePointToLineSegment(float2 a, float2 b, float2 p, out float t, out float side)
    {
        float2 pa = p - a;
        float2 ba = b - a;
        side = pa.x * ba.y - pa.y * ba.x;
        side = side < 0 ? -1 : 1;
        t = saturate( dot(pa, ba) / dot(ba, ba) );
        return length( pa - ba * t );
    }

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
        float3 p0 = _BezierPoints[index];
        float3 p1 = _BezierPoints[index + 1];
        float3 p2 = _BezierPoints[index + 2];
        float3 p3 = _BezierPoints[index + 3];
        
        return EvalCubicBezier(p0, p1, p2, p3, t);
    }

    uint2 GetHashIndexRange(float2 worldXZPos)
    {
        int2 hash = worldXZPos / (_TerrainSize.xz / (float)_BezierLUTHashDim);
        uint2 hashInfo = (uint2)_BezierLUTHash[hash.y * _BezierLUTHashDim + hash.x];
        return hashInfo;
    }

    float4 GetLUTPoint(int hashIndex)
    {
        return _BezierLUTPoints[ _BezierLUTIndices[ hashIndex ] ];
    }

    float4 GetInfo(float2 worldXZPos)
    {
        float4 info = float4(MAX_DISTANCE, -1, -1, -1);

        /// Find LUT Point
        uint2 hashInfo = GetHashIndexRange(worldXZPos);

        UNITY_BRANCH
        if(hashInfo.y <= 0 || _BezierPointsCount < 4) return info;

        for(uint i = hashInfo.x; i < (hashInfo.x + hashInfo.y); i++)
        {
            uint index = (uint)_BezierLUTIndices[i];
            float4 p = _BezierLUTPoints[index];
            float dist = distance(worldXZPos, p.xz);
            if(dist < info.x)
            {
                info.x = dist;
                info.y = (float)index;
                info.z = 0;
                info.w = p.w; // t
            }
        }

        /// Refinement
        float offset = 0.5 / (float)(_PatchLUTSize);
        float t1 = info.w - offset;
        float t2 = info.w + offset;

        int patch = (int)info.y / _PatchLUTSize;

        if(info.w == 1) /// last point
        {
            patch -= 1;
        }
        
        info = float4(MAX_DISTANCE, -1, -1, -1);
        
        for(uint k = 0; k < _RefinementSteps; k++)
        {
            float ta = lerp(t1, t2, saturate( k    / (float)_RefinementSteps));
            float tb = lerp(t1, t2, saturate((k+1) / (float)_RefinementSteps));
            int patchIndexA = patch;
            int patchIndexB = patch;

            if ( ta < 0 && patchIndexA > 0)
            {
                patchIndexA -= 1;
                ta = 1 + ta;
            }
            ta = saturate(ta);

            if ( tb <= 0 && patchIndexB > 0)
            {
                patchIndexB -= 1;
                tb = 1 + tb;
            }
            tb = saturate(tb);

            float3 p1 = EvalCubicBezier(patchIndexA * 3, ta);
            float3 p2 = EvalCubicBezier(patchIndexB * 3, tb);
                        
            float t;
            float side;
            float dist = DistancePointToLineSegment(p1.xz, p2.xz, worldXZPos, t, side);
            if(dist < info.x)
            {
                info = float4(dist, side, patchIndexA, ta + (tb - ta) * t);
            }
        }

        return info;
    }

    float2 GetRoadUV(float4 roadInfo, float roadContrib, float3 worldPos)
    {
        return float2(0, 0);
        // //float2 roadUV = float2(0, 0);
        // float uvY = (roadInfo.x / _RoadTransition.x) * 0.5 + 0.5;

        // float3 p1 = EvalCubicBezier(roadInfo.z, 0);
        // float3 p2 = EvalCubicBezier(roadInfo.z, 1);
        // float myt;
        // float dist = DistancePointToLineSegment(p1.xz, p2.xz, worldPos.xz, myt);

        // float uvX = frac(distance(p1, p2) * roadInfo.w / 8);

        // float2 roadUV = float2(uvX, uvY);
        // roadUV = TRANSFORM_TEX(roadUV, _RoadAlbedo);
    }

    float GetRoadDisplacement(float2 worldXZPos, float terrainHeight, out float4 roadInfo)
    {
            UNITY_BRANCH
            if(!_CarvingEnabled || _BezierPointsCount < 4)
            {
                roadInfo = float4(MAX_DISTANCE, -1, -1, -1);
                return 0;
            }

            roadInfo = GetInfo(worldXZPos);
            float3 bezierPoint = EvalCubicBezier(roadInfo.z * 3, roadInfo.w);
            float bezierHeight = (bezierPoint.y / _TerrainSize.y - 0.5) * 2;
            
            float roadContrib = smoothstep(
                    _CarvingTransition.x + _CarvingTransition.y + 0.0001,// * _RoadTransition.z, 
                    _CarvingTransition.x, 
                    pow(roadInfo.x, _CarvingTransition.w) );

            float roadDisplacement = (bezierHeight - terrainHeight) * roadContrib;
            return clamp(roadDisplacement, -1, 1);
    }

#endif