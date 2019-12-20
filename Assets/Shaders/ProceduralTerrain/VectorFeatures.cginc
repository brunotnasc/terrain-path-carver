// *************************************** //
// Author: Bruno Torres do Nascimento
// Last Modified: Dec 12 2019
// *************************************** //

#if !defined(MY_VECTOR_FEATURES_INCLUDED)
    #define MY_VECTOR_FEATURES_INCLUDED

    #define MAX_FLOAT 3.4e38 /// NEAR max float value

    #if defined(USE_BLENDING)
        #define BLEND_FUNCTION(a, b, f) (SmoothMinPolyCubic(a, b, f))
    #else /// NO BLENDING
        #define BLEND_FUNCTION(a, b, f) (min(a, b))
    #endif

    #if defined(CUBIC)
        #define DEGREE 3
        #define DIST_FUNCTION(k, p, i) DistCubicIterative(_CtrlPts[k], _CtrlPts[k+1], _CtrlPts[k+2], _CtrlPts[k+3], p, i);
    #else /// QUADRATIC
        #define DEGREE 2
        #if defined(ANALYTICAL)
            #define DIST_FUNCTION(k, p, i) DistQuadraticAnalytical(_CtrlPts[k], _CtrlPts[k+1], _CtrlPts[k+2], p);
        #else /// ITERATIVE
            #define DIST_FUNCTION(k, p, i) DistQuadraticIterative(_CtrlPts[k], _CtrlPts[k+1], _CtrlPts[k+2], p, i);
        #endif
    #endif

    StructuredBuffer<int2> _Hash;
    StructuredBuffer<int> _HashTable;
    StructuredBuffer<float3> _CtrlPts;
    int _HashDim;

    float _CarvingEnabled;
    float _Carving;
    float _LateralSmoothing;
    float4 _CarvingTransition;
    float _BlendFactor;
    int _Iterations;

    ////////////////////////////////////////////////////////////////////////

    /////////////// AUX FUNCTIONS

    /// https://iquilezles.org/www/articles/smin/smin.htm
    float SmoothMinPolyCubic(float a, float b, float k)
    {
        float h = max(k - abs(a-b), 0.0 ) / k;
        return min(a, b) - h*h*h*k* (1.0/6.0);
    }

    /// https://iquilezles.org/www/articles/smin/smin.htm
    float SmoothMinExp(float a, float b, float k)
    {
        float res = exp2(-k*a) + exp2(-k*b);
        return -log2(res) / k;
    }

    float DistLineSeg(float2 a, float2 b, float2 p, out float t)
    {
        float2 pa = p - a, ba = b - a;
        t = saturate(dot(pa, ba) / dot(ba, ba));
        return length(pa - ba * t);
    }

    float DistLineSeg(float2 a, float2 b, float2 p)
    {
        float t;
        return DistLineSeg(a, b, p, t);
    }

    float DistLineSeg(float2 a, float2 b, float2 p, out float t, out float side)
    {
        float2 pa = p - a, ba = b - a;
        side = (pa.x * ba.y - pa.y * ba.x) < 0 ? -1 : 1;
        t = saturate(dot(pa, ba) / dot(ba, ba));
        return length(pa - ba * t);
    }

    /////////////////////////////

    /////////////// BÉZIER FUNCTIONS

    #define EVAL_CUBIC(type, name) \
        type name(type p0, type p1, type p2, type p3, float t) { \
            float u = (1 - t); return u*u*u*p0 + 3*t*u*u*p1 + 3*t*t*u*p2 + t*t*t*p3; }

    #define EVAL_QUADRATIC(type, name) \
        type name(type p0, type p1, type p2, float t) { \
            float u = (1 - t); return u*u*p0 + 2*t*u*p1 + t*t*p2; }

    /// Overloads
    EVAL_CUBIC(float, EvalCubic1D)
    EVAL_CUBIC(float2, EvalCubic2D)
    EVAL_CUBIC(float3, EvalCubic3D)
    EVAL_QUADRATIC(float, EvalQuadratic1D)
    EVAL_QUADRATIC(float2, EvalQuadratic2D)
    EVAL_QUADRATIC(float3, EvalQuadratic3D)

    // float3 EvalCubicBezier(float3 p0, float3 p1, float3 p2, float3 p3, float t)
    // {
        //     float u = (1 - t);    
        //     return u*u*u*p0 + 3*t*u*u*p1 + 3*t*t*u*p2 + t*t*t*p3;
    // }

    // float3 EvalQuadraticBezier(float3 p0, float3 p1, float3 p2, float t)
    // {
        //     float u = (1 - t);
        //     return u*u*p0 + 2*t*u*p1 + t*t*p2;
    // }

    /// https://iquilezles.org/www/articles/distfunctions2d/distfunctions2d.htm
    float4 DistQuadraticAnalytical(float3 A, float3 B, float3 C, float2 pos)
    {    
        float2 a = B.xz - A.xz;
        float2 b = A.xz - 2.0*B.xz + C.xz;
        float2 c = a * 2.0;
        float2 d = A.xz - pos;
        float kk = 1.0 / dot(b,b);
        float kx = kk * dot(a,b);
        float ky = kk * (2.0*dot(a,a)+dot(d,b)) / 3.0;
        float kz = kk * dot(d,a);
        float p = ky - kx*kx;
        float p3 = p*p*p;
        float q = kx*(2.0*kx*kx - 3.0*ky) + kz;
        float h = q*q + 4.0*p3;
        if( h >= 0.0)
        {
            h = sqrt(h);
            float2 x = (float2(h, -h) - q) / 2.0;
            float2 uv = sign(x)*pow(abs(x), 1.0/3.0);
            float t = saturate(uv.x + uv.y - kx);
            float2 qos = d + (c + b*t)*t;
            return float4(EvalQuadratic3D(A, B, C, t), sqrt(dot(qos, qos)));
            //return sqrt(dot(qos, qos));
        }
        else
        {
            float z = sqrt(-p);
            float v = acos( q/(p*z*2.0) ) / 3.0;
            float m = cos(v);
            float n = sin(v)*1.732050808;
            float3 t = float3(m + m, -n - m, n - m) * z - kx;
            t = saturate(t);
            float2 qos1 = d + (c + b*t.x)*t.x; /// point at 1st root
            float2 qos2 = d + (c + b*t.y)*t.y; /// point at 2nd root
            float d1 = dot(qos1, qos1);
            float d2 = dot(qos2, qos2);
            /// 3rd root can be ignored
            /// returns the closest root
            return d1 < d2 ? float4(EvalQuadratic3D(A, B, C, t.x), sqrt(d1)) : float4(EvalQuadratic3D(A, B, C, t.y), sqrt(d2));
            //return d1 < d2 ? sqrt(d1) : sqrt(d2);
        }
    }

    /// Brute force
    float4 DistQuadraticIterative(float3 p0, float3 p1, float3 p2, float2 pos, int iterations)
    {
        float4 res = float4(0,0,0, MAX_FLOAT);
        for(int k = 0; k < iterations; k++)
        {
            float ta = float(k) / float(iterations);
            float tb = float(k + 1) / float(iterations);
            float3 pa = EvalQuadratic3D(p0, p1, p2, ta);
            float3 pb = EvalQuadratic3D(p0, p1, p2, tb);
            float t;
            float d = DistLineSeg(pa.xz, pb.xz, pos, t); /// XZ plane
            if(d < res.w) res = float4(pa+t*(pb-pa), d);
        }
        return res;
    }

    /// Brute force
    float4 DistCubicIterative(float3 p0, float3 p1, float3 p2, float3 p3, float2 pos, int iterations)
    {
        float4 res = float4(0,0,0, MAX_FLOAT);
        for(int k = 0; k < iterations; k++)
        {
            float ta = float(k) / float(iterations);
            float tb = float(k + 1) / float(iterations);
            float3 pa = EvalCubic3D(p0, p1, p2, p3, ta);
            float3 pb = EvalCubic3D(p0, p1, p2, p3, tb);
            float t;
            float d = DistLineSeg(pa.xz, pb.xz, pos, t); /// XZ plane
            if(d < res.w) res = float4(pa+t*(pb-pa), d);
        }
        return res;
    }

    /////////////////////////////
    
    int2 GetHashCell(float2 worldXZPos)
    {
        int2 cell = worldXZPos * _HashDim / _TerrainSize.xz;
        return _Hash[cell.x + cell.y * _HashDim];
    }

    float2 GetDistanceInCell(float2 worldXZPos, int2 hashCell)
    {
        float distance = MAX_FLOAT;
        float height = 0;
        /// For each Bézier curve
        for(int i = hashCell.x; i < (hashCell.x + hashCell.y); i++)
        {
            int k = _HashTable[i] * DEGREE;
            float4 res = DIST_FUNCTION(k, worldXZPos, _Iterations);
            float2 h = float2(height, res.y);
            float2 d = float2(res.w, distance);
            //height = dot(h, d*d) / dot(d, d);
            height = res.w < distance ? res.y : height;
            distance = BLEND_FUNCTION(distance, res.w, _BlendFactor);
        }
        return float2(distance, height);
    }

    float GetRoadDisplacement(float2 worldXZPos, float terrainHeight, out float2 dh)
    {
        // roadInfo = float4(0,0,0,0);
        // return 0;
        // UNITY_BRANCH
        //if(!_CarvingEnabled)
        //{
            //dh = float2(MAX_DISTANCE, 0);
            //return 0;
        //}

        // roadInfo = GetInfo(worldXZPos);
        // float3 bezierPoint = EvalCubicBezier(roadInfo.z * 3, roadInfo.w);
        // float bezierHeight = (bezierPoint.y / _TerrainSize.y - 0.5) * 2;
        
        // float roadContrib = smoothstep(
        // _CarvingTransition.x + _CarvingTransition.y + 0.0001,// * _RoadTransition.z, 
        // _CarvingTransition.x, 
        // pow(roadInfo.x, _CarvingTransition.w) );

        dh = GetDistanceInCell(worldXZPos, GetHashCell(worldXZPos));
        dh.y = (dh.y / _TerrainSize.y);// - 0.5) * 2; /// normalized height [-1, 1]

        float roadContrib = smoothstep(
            _CarvingTransition.x + _CarvingTransition.y + 0.0001,// * _RoadTransition.z, 
            _CarvingTransition.x, 
            pow(dh.x, _CarvingTransition.w));

        float roadDisplacement = (dh.y - terrainHeight) * roadContrib;
        return clamp(roadDisplacement, -1, 1);
        //return roadDisplacement;
    }

#endif