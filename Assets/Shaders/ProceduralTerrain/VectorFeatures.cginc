#if !defined(MY_VECTOR_FEATURES_INCLUDED)
    #define MY_VECTOR_FEATURES_INCLUDED

    #define MAX_FLOAT 3.4e38 /// NEAR max float value

    #if defined(BLEND_DISTANCE)
        #define BLEND_DISTANCE_FUNCTION(a, b, f) SmoothMinPolyCubic(a, b, f)
    #else /// NO BLENDING
        #define BLEND_DISTANCE_FUNCTION(a, b, f) (min(a, b))
    #endif

    #if defined(BLEND_HEIGHT)
        #define BLEND_HEIGHT_FUNCTION(c, i) GetBlendedHeight(c, i);
    #else /// NO BLENDING
        #define BLEND_HEIGHT_FUNCTION(c, i) ((c).x)
    #endif

    #if defined(USE_INCLINATION)
        #define APPLY_INCLINATION_FUNCTION(c, i, s) GetInclinedHeight(c, i, s);
    #else /// NO INCLINATION
        #define APPLY_INCLINATION_FUNCTION(c, i, s) ((c).x)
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
    _CarvingParameters.x * 0.5 + max(0.001, _CarvingParameters.y), \
    _CarvingParameters.x * 0.5, \
    dist)

    StructuredBuffer<int2> _PivotTable;
    StructuredBuffer<int> _HashTable;
    StructuredBuffer<float4> _CtrlPts;
    int2 _HashDim;
    float2 _HashOrigin;
    float2 _HashSize;
    float2 _HashCellSize;

    float4 _CarvingParameters; /// x: width | y: smoothing | z: | w: 
    float4 _InclinationParameters; /// x: | y: | z: | w: not used

    int _Iterations;
    float _BlendDistanceFactor;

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
        t = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-8));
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
        t = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-8));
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
        float b2 = dot(b, b);
        if (b2 < 1e-8)
        {
            float tLine, sLine;
            float dLine = DistLineSeg(p0.xz, p2.xz, pos, tLine, sLine);
            return float3(EvalQuadratic2D(p0.yw, p1.yw, p2.yw, tLine), sLine * dLine);
        }
        float kk = 1.0 / b2;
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
        if(any(worldXZPos < _HashOrigin) || any(worldXZPos >= (_HashOrigin + _HashSize)))
        {
            return int2(0, 0); /// Out of hash bounds
        }
        else
        {
            int2 cell = (worldXZPos - _HashOrigin) / _HashCellSize;
            return _PivotTable[cell.x + cell.y * _HashDim.x];
        }
    }

    float GetBlendedHeight(float4 closest, float4 onInfluence)
    {
        float avgOnInfluenceH = onInfluence.x / max(0.001, onInfluence.w);
        float blendingValue = smoothstep(_CarvingParameters.z, _CarvingParameters.w, closest.w);
        return lerp(avgOnInfluenceH, closest.x, blendingValue);
    }

    float GetInclinedHeight(float4 closest, float4 onInfluence, float side)
    {
        float inclinationStr = smoothstep(_InclinationParameters.x, _InclinationParameters.y, closest.w);
        float f = 1.0 / (sqrt(closest.y * closest.y + 1));
        float offset = closest.y * closest.z * f * pow(inclinationStr, _InclinationParameters.z);
        return closest.x - offset * side;
    }

    float4 EvalPositionInCell(float2 worldXZPos, int2 hashCell)
    {
        if(hashCell.y == 0) return float4(0, 0, MAX_DISTANCE, 0);

        /// x: height | y: curvature | z: distance | w: str
        float4 closest = float4(0, 0, MAX_FLOAT, 0);
        float4 onInfluence = float4(0, 0, MAX_FLOAT, 0);
        float closestDistanceSign = 0;

        /// For each Bézier curve
        for(int i = hashCell.x; i < (hashCell.x + hashCell.y); i++)
        {
            int k = _HashTable[i]; /// Curve's first control point index
            float4 current;
            current.xyz = DIST_FUNCTION(k, worldXZPos, _Iterations); /// x: height, y: curvature, z: distance
            float currentDistanceSign = sign(current.z);
            current.z = abs(current.z);
            current.w = CARVE_STRENGTH(current.z);
            onInfluence += current * float4(current.w, current.w, 1, 1);
            if(current.z < closest.z)
            {
                closestDistanceSign = currentDistanceSign;
                closest.xy = current.xy;
                closest.z = BLEND_DISTANCE_FUNCTION(closest.z, current.z, _BlendDistanceFactor);
                closest.w = CARVE_STRENGTH(closest.z);
            }
        }

        closest.x = BLEND_HEIGHT_FUNCTION(closest, onInfluence);
        closest.x = APPLY_INCLINATION_FUNCTION(closest, onInfluence, closestDistanceSign);
        closest.z *= closestDistanceSign;
        return closest;
    }

    float4 EvalPosition(float2 worldXZPos)
    {
        return EvalPositionInCell(worldXZPos, GetHashCell(worldXZPos));        
    }

    float GetPositionDisplacement(float4 positionInfo, float terrainHeight)
    {
        positionInfo.x = ((positionInfo.x / _TerrainSize.y) - 0.5) * 2.0; /// normalized height [-1, 1]
        return clamp((positionInfo.x - terrainHeight) * positionInfo.w, -1.0, 1.0);
    }

#endif