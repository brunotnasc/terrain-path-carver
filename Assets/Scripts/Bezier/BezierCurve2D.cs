using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

/// <summary>
/// 
/// </summary>
public class CubicBezierSpline2D : CubicBezierSpline
{
    public CubicBezierSpline2D(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity continuity) : base(smoothness, maxLateralInclination, inclinationMultiplier, continuity) { }

    public override void PushVertex(Vector4 vertex)
    {
        vertex.z = 0f;
        base.PushVertex(vertex);
    }

    public override void InsertVertex(int index, Vector4 vertex)
    {
        vertex.z = 0f;
        base.InsertVertex(index, vertex);
    }

    public override float[] GetInflectionPoints(int curveIndex)
    {
        try
        {
            Vector3[] coefs = GetCoefficients(curveIndex);
            return GetInflectionPoints(coefs[0], coefs[1], coefs[2]);
        }
        catch (System.Exception) { return new float[0]; }
    }

    public override int SplitCurveAtInflectionPoint(int curveIndex)
    {
        float[] infPts = GetInflectionPoints(curveIndex);
        float t;
        if (infPts.Length > 1)
        {
            Debug.LogError("There should be only one inflection point!");
            t = (infPts[0] + infPts[1]) * 0.5f;
        }
        else
        {
            t = infPts[0];
        }
        SplitCurveAt(curveIndex, t);
        return 1;
    }

    public override Rect GetRect(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromCubicBezier(p[0].x, p[1].x, p[2].x, p[3].x);
        Vector2 y = BezierUtils.GetMinMaxFromCubicBezier(p[0].y, p[1].y, p[2].y, p[3].y);
        Vector2 min = new Vector2(x.x, y.x);
        Vector2 max = new Vector2(x.y, y.y);
        return new Rect(min, max - min); /// XY plane
    }

    public override Bounds GetBounds(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromCubicBezier(p[0].x, p[1].x, p[2].x, p[3].x);
        Vector2 y = BezierUtils.GetMinMaxFromCubicBezier(p[0].y, p[1].y, p[2].y, p[3].y);
        Vector3 min = new Vector3(x.x, y.x, 0f);
        Vector3 max = new Vector3(x.y, y.y, 0f);
        Vector3 size = max - min;
        return new Bounds(min + size * 0.5f, size);
    }
}

/// <summary>
/// 
/// </summary>
public class QuadraticBezierSpline2D : QuadraticBezierSpline
{
    public QuadraticBezierSpline2D(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity continuity) : base(smoothness, maxLateralInclination, inclinationMultiplier, continuity) { }

    public QuadraticBezierSpline2D(CubicBezierSpline2D cubicSpline) : base(cubicSpline) { }

    public override void ConvertCubicToQuadratic(CubicBezierSpline cubicSpline)
    {
        CubicBezierSpline2D tmpCubic = new CubicBezierSpline2D(cubicSpline.smoothness, cubicSpline.maxLateralInclination, cubicSpline.inclinationMultiplier, cubicSpline.continuity);

        tmpCubic.vertexList.AddRange(cubicSpline.vertexList);
        tmpCubic.handleList.AddRange(cubicSpline.handleList);

        int curveCount = tmpCubic.CurveCount;
        int splitCount = 0;
        for (int i = 0; i < curveCount; i++)
        {
            try { splitCount += tmpCubic.SplitCurveAtInflectionPoint(i + splitCount); }
            /// If there are no inflection points, split at the middle
            catch (System.Exception) { tmpCubic.SplitCurveAt(i + splitCount, 0.5f); splitCount++; }
        }

        vertexList.AddRange(tmpCubic.vertexList);
        for (int i = 0; i < CurveCount; i++)
        {
            Vector2 p0 = tmpCubic.vertexList[i];
            Vector2 p1 = tmpCubic.handleList[i * 2];
            Vector2 p2 = tmpCubic.handleList[i * 2 + 1];
            Vector2 p3 = tmpCubic.vertexList[i + 1];
            try
            {
                handleList.Add(DeriveHandleFromCubicCurve2D(p0, p1, p2, p3));
            }
            catch (System.Exception e)
            {
                Debug.LogError(string.Format("Error converting curve {0}! {1}", i, e.Message));
                handleList.Add((p1 + p2) * 0.5f);
            }
        }
    }

    public override void PushVertex(Vector4 vertex)
    {
        vertex.z = 0f;
        base.PushVertex(vertex);
    }

    public override void InsertVertex(int index, Vector4 vertex)
    {
        vertex.z = 0f;
        base.InsertVertex(index, vertex);
    }

    public Vector2 GetClosestPointOnSpline(Vector2 point)
    {
        Vector2 closest = default;
        float minSqrDistance = float.PositiveInfinity;

        for (int i = 0; i < CurveCount; i++)
        {
            float[] roots = GetCurveRoots(i, point);
            foreach (float r in roots)
            {
                Vector2 current = Evaluate(i, r);
                float sqrDistance = (point - current).sqrMagnitude;
                if (sqrDistance < minSqrDistance)
                {
                    closest = current;
                    minSqrDistance = sqrDistance;
                }
            }
        }

        return closest;
    }

    /// <summary>
    /// https://www.mathemania.com/lesson/cardanos-formula-solving-cubic-equations/
    /// https://brilliant.org/wiki/cardano-method/#cardanos-formula
    /// https://www.youtube.com/watch?v=N-KXStupwsc
    /// https://iquilezles.org/www/articles/distfunctions2d/distfunctions2d.htm
    /// </summary>
    /// <returns></returns>
    public float[] GetCurveRoots(int curveIndex, Vector2 point)
    {
        Vector2 sdRoots = SdBezier2D(vertexList[curveIndex], handleList[curveIndex], vertexList[curveIndex + 1], point);
        List<float> roots = new List<float>() { sdRoots.x };
        if (sdRoots.y > float.NegativeInfinity) roots.Add(sdRoots.y);
        return roots.ToArray();

        /*
        const float By_3 = 0.33333333333333333333333333333333f; /// 1/3
        const float By_54 = 0.01851851851851851851851851851852f; /// 1/54
        const float TwoPI_3 = 2.0943951023931954923084289221863f; /// 2PI/3
        const float FourPI_3 = 4.1887902047863909846168578443727f; /// 4PI/3

        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex];
        Vector2 p2 = vertexList[curveIndex + 1];

        Vector2 coefA = +1 * p0 - 2 * p1 + p2;
        Vector2 coefB = -2 * p0 + 2 * p1;
        Vector2 coefC = p0 - point;

        float l = Math.Abs(Cross2D(p1 - p0, p2 - p0));
        if (l < MY_EPSILON) /// Check if the curve is a line
        {
            Polyline2D.DistancePointToLineSegment(p0, p2, point, out float tLine, out _);

            Vector2 lineSeg = p2 - p0;
            float uu = coefB.magnitude * Math.Sign(Vector2.Dot(coefB, lineSeg));
            float vv = coefA.magnitude * Math.Sign(Vector2.Dot(coefA, lineSeg));

            float dd = uu * uu + 4.0f * vv * tLine * lineSeg.magnitude;

            if (dd < 0) throw new Exception("Out of bounds!");

            float ra = (-uu + (float)Math.Sqrt(dd)) / (2.0f * vv);
            float rb = (-uu - (float)Math.Sqrt(dd)) / (2.0f * vv);
            return new float[] { ra, rb };
        }

        float k = 1.0f / (4.0f * Vector2.Dot(coefA, coefA));
        float a = 6.0f * k * Vector2.Dot(coefA, coefB);
        float b = 2.0f * k * (2 * Vector2.Dot(coefA, coefC) + Vector2.Dot(coefB, coefB));
        float c = 2.0f * k * Vector2.Dot(coefB, coefC);
        float offset = -a * By_3;

        float p = (3.0f * b - a * a) * By_3;
        float s = (2.0f * a * a * a - 9.0f * a * b + 27f * c) * By_54;
        float t = p * By_3;
        float delta = s * s + t * t * t;

        float SecondeDerivative(float x)
        {
            //x = (x < 0) ? 0.0 : ((x > 1) ? 1.0 : x);
            return 1.0f;// 3.0f * x * x + 2.0f * a * x + b;
        }

        List<float> roots = new List<float>();
        float r1, r2, r3;

        float Cbrt(float v)
        {
            float sign = Math.Sign(v);
            return sign * (float)Math.Pow(Math.Abs(v), By_3);
        }

        if (delta >= 0.0)
        {
            delta = (float)Math.Sqrt(delta);
            float t1 = -s + delta;
            float t2 = -s - delta;
            r1 = Cbrt(t1) + Cbrt(t2) + offset;
            float d1 = SecondeDerivative(r1);
            if (d1 >= 0) roots.Add(r1);
        }
        else
        {
            float r = (float)Math.Sqrt(s * s - delta);
            float tau = 2.0f * (float)Math.Pow(r, 1.0 / 3.0);
            float omega = (float)Math.Atan(Math.Tan(-Math.Sqrt(-delta) / s)) * By_3;
            r1 = tau * (float)Math.Cos(omega) + offset;
            r2 = tau * (float)Math.Cos(omega + TwoPI_3) + offset;
            r3 = tau * (float)Math.Cos(omega + FourPI_3) + offset;

            float d1 = SecondeDerivative(r1);
            float d2 = SecondeDerivative(r2);
            float d3 = SecondeDerivative(r3);
            if (d1 >= 0) roots.Add(r1);
            if (d2 >= 0) roots.Add(r2);
            if (d3 >= 0) roots.Add(r3);
        }

        Vector3 sdRoots = SdBezier(p0, p1, p2, point);

        roots.Clear();
        roots.Add(sdRoots.x);
        if (sdRoots.y > float.NegativeInfinity) roots.Add(sdRoots.y);
        if (sdRoots.z > float.NegativeInfinity) roots.Add(sdRoots.z);

        foreach (float r in roots)
        {
            Debug.Assert(SecondeDerivative(r) >= 0f);
        }

        return roots.ToArray();
        */
    }

    /// <summary>
    /// https://iquilezles.org/www/articles/distfunctions2d/distfunctions2d.htm
    /// </summary>
    /// <returns></returns>
    private Vector2 SdBezier2D(Vector2 A, Vector2 B, Vector2 C, Vector2 point)
    {
        Vector2 a = B - A;
        Vector2 b = A - 2.0f * B + C;
        Vector2 d = A - point;
        float kk = 1.0f / Vector2.Dot(b, b);
        float kx = kk * Vector2.Dot(a, b);
        float ky = kk * (2.0f * Vector2.Dot(a, a) + Vector2.Dot(d, b)) / 3.0f;
        float kz = kk * Vector2.Dot(d, a);
        float p = ky - kx * kx;
        float p3 = p * p * p;
        float q = kx * (2.0f * kx * kx - 3.0f * ky) + kz;
        float h = q * q + 4.0f * p3;
        if (h >= 0.0)
        {
            h = (float)Math.Sqrt(h);
            Vector2 x = new Vector2(h - q, -h - q) / 2.0f;
            Vector2 uv = new Vector2((float)(Math.Sign(x.x) * Math.Pow(Math.Abs(x.x), 1.0 / 3.0)), (float)(Math.Sign(x.y) * Math.Pow(Math.Abs(x.y), 1.0 / 3.0)));
            float r1 = uv.x + uv.y - kx;
            return new Vector2(r1, float.NegativeInfinity);
        }
        else
        {
            float z = (float)Math.Sqrt(-p);
            float v = (float)Math.Acos(q / (p * z * 2.0f)) / 3.0f;
            float m = (float)Math.Cos(v);
            float n = (float)Math.Sin(v) * 1.732050808f;
            float r1 = (m + m) * z - kx;
            float r2 = (-n - m) * z - kx;
            //float r3 = (n - m) * z - kx; /// Can be ignored (local maximum)
            return new Vector2(r1, r2);
        }
    }

    public override Rect GetRect(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].x, p[1].x, p[2].x);
        Vector2 y = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].y, p[1].y, p[2].y);
        Vector2 min = new Vector2(x.x, y.x);
        Vector2 max = new Vector2(x.y, y.y);
        return new Rect(min, max - min); /// XY plane
    }

    public override Bounds GetBounds(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].x, p[1].x, p[2].x);
        Vector2 y = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].y, p[1].y, p[2].y);
        Vector3 min = new Vector3(x.x, y.x, 0f);
        Vector3 max = new Vector3(x.y, y.y, 0f);
        Vector3 size = max - min;
        return new Bounds(min + size * 0.5f, size);
    }
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class Polyline2D : RenderableLine<Vector2>
{
    public override void PushVertex(Vector2 vertex)
    {
        vertexList.Add(vertex);
    }

    public override void InsertVertex(int index, Vector2 vertex)
    {
        vertexList.Insert(index, vertex);
    }

    public override Vector2 PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override Vector2 RemoveVertex(int index)
    {
        if (vertexList.Count == 0) throw new System.InvalidOperationException("Vertex List is empty!");
        Vector2 vertex = vertexList.Last();
        vertexList.RemoveAt(vertexList.Count - 1);
        return vertex;
    }

    public override void Clear()
    {
        vertexList.Clear();
    }

    public override void UpdateMeshes(float vertexSize, float sampleDistance)
    {
        vertex.mesh = MeshGenerator.CreatePointMesh(vertexList, vertexSize, MeshGenerator.PointShape.Sphere);
        line.mesh = MeshGenerator.CreateLineMesh(vertexList);
    }

    public static float DistancePointToLineSegment(Vector2 a, Vector2 b, Vector2 p, out float t, out float side)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        side = pa.x * ba.y - pa.y * ba.x;
        side = side < 0 ? -1 : 1;
        t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * t).magnitude;
    }
}