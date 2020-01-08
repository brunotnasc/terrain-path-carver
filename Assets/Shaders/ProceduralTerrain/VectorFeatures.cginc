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

    #define CARVE_STRENGTH(dist) smoothstep( \
    _CarvingParameters.x * 0.5 + _CarvingParameters.y + 0.0001, \
    _CarvingParameters.x * 0.5, \
    dist)

    StructuredBuffer<int2> _Hash;
    StructuredBuffer<int> _HashTable;
    StructuredBuffer<float4> _CtrlPts;
    int _HashDim;

    float _CarvingEnabled;
    float _Carving;
    float _LateralSmoothing;
    float4 _CarvingParameters; /// x: width | y: smoothing | z: | w: 
    float4 _InclinationParameters; /// x: | y: | z: | w:
    float _BlendFactor;
    int _Iterations;

    float _AvgHeight;
    float _AvgRoots;
    float _UseInclination;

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

    float Cross2D(float2 a, float2 b)
    {
        return a.x * b.y - a.y * b.x;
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

    float DistLineSeg(float2 a, float2 b, float2 p, out float t, out float s)
    {
        float2 pa = p - a, ba = b - a;
        s = sign(Cross2D(ba, pa)); /// +1: point on the left | -1: point on the right
        s += s == 0; /// prevent s == 0;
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
    EVAL_CUBIC(float4, EvalCubic4D)
    EVAL_QUADRATIC(float, EvalQuadratic1D)
    EVAL_QUADRATIC(float2, EvalQuadratic2D)
    EVAL_QUADRATIC(float3, EvalQuadratic3D)
    EVAL_QUADRATIC(float4, EvalQuadratic4D)

    float GetQuadraticBezierSign(float2 a, float2 b, float t, float2 pos)
    {
        float2 g = 2.0 * a * t + b; /// gradient
        float s = -sign(Cross2D(g, pos)); /// +1: point on the left | -1: point on the right
        s += s == 0; /// prevent s == 0;
        return s;
    }

    /// https://iquilezles.org/www/articles/distfunctions2d/distfunctions2d.htm
    float3 DistQuadraticAnalytical(float4 p0, float4 p1, float4 p2, float2 pos)
    {    
        float2 a = p1.xz - p0.xz;
        float2 b = p0.xz - 2.0 * p1.xz + p2.xz;
        float2 c = a * 2.0;
        float2 d = p0.xz - pos;
        float kk = 1.0 / dot(b,b);
        float kx = kk * dot(a,b);
        float ky = kk * (2.0 * dot(a,a) + dot(d,b)) / 3.0;
        float kz = kk * dot(d,a);
        float p = ky - kx * kx;
        float q = kx * (2.0 * kx * kx - 3.0 * ky) + kz;
        float h = q * q + 4.0 * p * p * p;
        if( h >= 0.0)
        {
            h = sqrt(h);
            float2 x = (float2(h, -h) - q) / 2.0;
            float2 uv = sign(x) * pow(abs(x), 1.0/3.0);
            float t = saturate(uv.x + uv.y - kx);
            float2 qos = d + (c + b * t) * t;

            float s = GetQuadraticBezierSign(b, c, t, qos);
            return float3(EvalQuadratic2D(p0.yw, p1.yw, p2.yw, t), s * length(qos));
        }
        else
        {
            float z = sqrt(-p);
            float v = acos(q / (p * z * 2.0)) / 3.0;
            float m = cos(v);
            float n = sin(v) * 1.732050808;
            float3 t = saturate(float3(m + m, -n - m, n - m) * z - kx);
            float2 qos1 = d + (c + b * t.x) * t.x; /// point at 1st root
            float2 qos2 = d + (c + b * t.y) * t.y; /// point at 2nd root
            float sqrD1 = dot(qos1, qos1);
            float sqrD2 = dot(qos2, qos2);
            float4 closest = sqrD1 < sqrD2 ? float4(qos1.xy, sqrD1, t.x) : float4(qos2.xy, sqrD2, t.y);
            /// 3rd root can be ignored

            float s = GetQuadraticBezierSign(b, c, closest.w, closest.xy);
            return float3(EvalQuadratic2D(p0.yw, p1.yw, p2.yw, closest.w), s * sqrt(closest.z));

            // UNITY_BRANCH
            // if(_AvgRoots)
            // {
                //     d1 = sqrt(d1);
                //     d2 = sqrt(d2);

                //     float c1 = CARVE_STRENGTH(d1) * (t.x > 0.0 && t.x < 1.0);
                //     float c2 = CARVE_STRENGTH(d2) * (t.y > 0.0 && t.y < 1.0);

                //     float h1 = EvalQuadratic1D(A.y, B.y, C.y, t.x);
                //     float h2 = EvalQuadratic1D(A.y, B.y, C.y, t.y);
                
                //     float h = (h1 * c1 + h2 * c2) / max(0.001, (c1 + c2));

                //     return float4(0, h, 0, min(d1, d2));
            // }
        }
    }

    /// Brute force
    float3 DistQuadraticIterative(float4 p0, float4 p1, float4 p2, float2 pos, int iterations)
    {
        float3 res = float3(0, 0, MAX_FLOAT);
        for(int k = 0; k < iterations; k++)
        {
            float ta = float(k) / float(iterations);
            float tb = float(k + 1) / float(iterations);
            float4 pa = EvalQuadratic4D(p0, p1, p2, ta);
            float4 pb = EvalQuadratic4D(p0, p1, p2, tb);
            float t, s;
            float d = DistLineSeg(pa.xz, pb.xz, pos, t, s); /// XZ plane
            if(d < abs(res.z)) res = float3((pa+t*(pb-pa)).yw, d * s);
        }
        return res;
    }

    /// Brute force
    float3 DistCubicIterative(float4 p0, float4 p1, float4 p2, float4 p3, float2 pos, int iterations)
    {
        float3 res = float3(0, 0, MAX_FLOAT);
        for(int k = 0; k < iterations; k++)
        {
            float ta = float(k) / float(iterations);
            float tb = float(k + 1) / float(iterations);
            float4 pa = EvalCubic4D(p0, p1, p2, p3, ta);
            float4 pb = EvalCubic4D(p0, p1, p2, p3, tb);
            float t, s;
            float d = DistLineSeg(pa.xz, pb.xz, pos, t, s); /// XZ plane
            if(d < abs(res.z)) res = float3((pa+t*(pb-pa)).yw, d * s);
        }
        return res;
    }

    /////////////////////////////
    
    int2 GetHashCell(float2 worldXZPos)
    {
        int2 cell = worldXZPos * _HashDim / _TerrainSize.xz;
        return _Hash[cell.x + cell.y * _HashDim];
    }

    float GetInclinationOffset(float curvature, float distance)
    {
        //UNITY_BRANCH
        //if(!_UseInclination) return 0;

        float str = CARVE_STRENGTH(abs(distance));
        float inclStr = smoothstep(_InclinationParameters.x, _InclinationParameters.y, str);
        float offset = curvature * distance * pow(inclStr, _InclinationParameters.z);
        return -offset;
    }

    float3 EvalPointInCell(float2 worldXZPos, int2 hashCell)
    {
        float distance = MAX_FLOAT;
        float closestHeight = 0;
        float closestCurvature = 0;
        float accHeight = 0;
        float accStrength = 0;
        float s = 0;

        float accCurvature = 0;

        /// For each Bézier curve
        for(int i = hashCell.x; i < (hashCell.x + hashCell.y); i++)
        {
            int k = _HashTable[i]; /// Curve first control points index
            float3 res = DIST_FUNCTION(k, worldXZPos, _Iterations); /// x: height, y: curvature, z: distance
            float absDist = abs(res.z);
            float str = CARVE_STRENGTH(absDist);
            accHeight += str * res.x;
            accCurvature += str * res.y;
            accStrength += str;
            if(absDist < abs(distance))
            {
                s = sign(res.z);
                closestHeight = res.x;
                closestCurvature = res.y;
            }
            distance = s * BLEND_FUNCTION(abs(distance), absDist, _BlendFactor);
        }

        UNITY_BRANCH
        if(_AvgHeight)
        {
            float avgHeight = accHeight / max(0.001, accStrength);
            float str = smoothstep(_CarvingParameters.z, _CarvingParameters.w, CARVE_STRENGTH(abs(distance)));
            closestHeight = lerp(avgHeight, closestHeight, str);
        }

        UNITY_BRANCH
        if(_UseInclination)
        {
            float rrr = 1.0 / (sqrt(abs(closestCurvature) * abs(closestCurvature) + 1));



            //closestHeight += GetInclinationOffset(closestCurvature, distance * rrr);
            closestHeight += GetInclinationOffset(accCurvature / max(0.001, accStrength), distance * rrr);
        }

        return float3(distance, closestHeight, closestCurvature);
    }

    float GetRoadDisplacement(float2 worldXZPos, float terrainHeight, out float3 dhc)
    {
        // UNITY_BRANCH
        //if(!_CarvingEnabled)
        //{
            //dh = float2(MAX_DISTANCE, 0);
            //return 0;
        //}

        dhc = EvalPointInCell(worldXZPos, GetHashCell(worldXZPos));
        dhc.y = ((dhc.y / _TerrainSize.y) - 0.5) * 2; /// normalized height
        //float c = sign(dhc.x);
        float str = CARVE_STRENGTH(abs(dhc.x));
        float roadDisplacement = (dhc.y - terrainHeight/* + (1 - dhc.z) * c * 0.1*/) * str;
        dhc.z = str;
        return clamp(roadDisplacement, -1, 1);
    }

#endif