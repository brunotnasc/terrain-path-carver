using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using System;

/// <summary>
/// 
/// </summary>
public class CubicBezierSpline2D : CubicBezierSpline
{
    public CubicBezierSpline2D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
    : base(curveColor, controlPointColor, smoothness, continuity) { }

    public override float[] GetInflectionPointParameters(int curveIndex)
    {
        GetInflectionCoefficients(curveIndex, out Vector3 coefA, out Vector3 coefB, out Vector3 coefC);

        List<float> infPts = new List<float>();
        try { infPts.AddRange(GetRootsPlanar(coefA, coefB, coefC)); } catch (System.Exception) { }
        return infPts.ToArray();
    }

    public override void PushVertex(Vector3 vertex)
    {
        vertex.z = 0f;
        base.PushVertex(vertex);
    }

    public override void InsertVertex(int index, Vector3 vertex)
    {
        vertex.z = 0f;
        base.InsertVertex(index, vertex);
    }
}

/// <summary>
/// 
/// </summary>
public class QuadraticBezierSpline2D : QuadraticBezierSpline
{
    public QuadraticBezierSpline2D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
    : base(curveColor, controlPointColor, smoothness, continuity) { }

    public QuadraticBezierSpline2D(CubicBezierSpline2D cubicSpline, Color curveColor, Color controlPointColor) : base(cubicSpline, curveColor, controlPointColor) { }

    public QuadraticBezierSpline2D(CubicBezierSpline2D cubicSpline) : base(cubicSpline, cubicSpline.CurveColor, cubicSpline.VertexColor) { }

    protected override void ConvertCubicToQuadratic(CubicBezierSpline cubicSpline)
    {
        CubicBezierSpline2D tmpCubic = new CubicBezierSpline2D(cubicSpline.CurveColor, cubicSpline.VertexColor, cubicSpline.Smoothness, cubicSpline.Continuity);

        tmpCubic.vertexList.AddRange(cubicSpline.vertexList);
        tmpCubic.handleList.AddRange(cubicSpline.handleList);

        int curveCount = tmpCubic.vertexList.Count - 1;
        for (int i = 0; i < curveCount; i++)
        {
            float t = 0.5f;
            try
            {
                float[] infPts = tmpCubic.GetInflectionPointParameters(i * 2);
                t = infPts.GroupBy(v => v).OrderByDescending(grp => grp.Count()).Select(grp => grp.Key).First(); /// Gets the most reoccurring inflection point
            }
            catch (System.Exception) { }

            tmpCubic.SplitCurve(i * 2, t); /// times 2 because the curves are being split in two, so the curve index is actually higher
        }

        vertexList.AddRange(tmpCubic.vertexList);
        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            Vector2 p0 = tmpCubic.vertexList[i];
            Vector2 p1 = tmpCubic.handleList[i * 2];
            Vector2 p2 = tmpCubic.handleList[i * 2 + 1];
            Vector2 p3 = tmpCubic.vertexList[i + 1];
            try
            {
                handleList.Add(DeriveHandleFromPlanarCubicCurve(p0, p1, p2, p3));
            }
            catch (System.Exception)
            {
                handleList.Add((p1 + p2) * 0.5f);
            }
        }
    }

    public override void PushVertex(Vector3 vertex)
    {
        vertex.z = 0f;
        base.PushVertex(vertex);
    }

    public override void InsertVertex(int index, Vector3 vertex)
    {
        vertex.z = 0f;
        base.InsertVertex(index, vertex);
    }

    public Vector2 GetClosestPointOnSpline(Vector2 point)
    {
        Vector2 closest = default;
        float minSqrDistance = float.PositiveInfinity;

        for (int i = 0; i < (vertexList.Count - 1); i++)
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
        const double By_3 = 0.33333333333333333333333333333333; /// 1/3
        const double By_54 = 0.01851851851851851851851851851852; /// 1/54
        const double TwoPI_3 = 2.0943951023931954923084289221863; /// 2PI/3
        const double FourPI_3 = 4.1887902047863909846168578443727; /// 4PI/3

        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex];
        Vector2 p2 = vertexList[curveIndex + 1];

        Vector2 coefA = +1 * p0 - 2 * p1 + p2;
        Vector2 coefB = -2 * p0 + 2 * p1;
        Vector2 coefC = p0 - point;

        //float aa = Vector2.Dot(coefA, coefA);
        float l = Math.Abs(Cross2D(p1 - p0, p2 - p0));
        if (l < MY_EPSILON) /// Check if the curve is a line
        {
            Polyline2D.DistancePointToLineSegment(p0, p2, point, out float tLine, out _);

            Vector2 lineSeg = p2 - p0;
            double uu = coefB.magnitude * Math.Sign(Vector2.Dot(coefB, lineSeg));
            double vv = coefA.magnitude * Math.Sign(Vector2.Dot(coefA, lineSeg));

            double dd = uu * uu + 4.0 * vv * tLine * lineSeg.magnitude;

            if (dd < 0) throw new Exception("Out of bounds!");

            double ra = (-uu + Math.Sqrt(dd)) / (2.0 * vv);
            double rb = (-uu - Math.Sqrt(dd)) / (2.0 * vv);
            return new float[] { (float)ra, (float)rb };
        }

        double k = 1.0 / (4.0 * Vector2.Dot(coefA, coefA));
        double a = 6.0 * k * Vector2.Dot(coefA, coefB);
        double b = 2.0 * k * (2 * Vector2.Dot(coefA, coefC) + Vector2.Dot(coefB, coefB));
        double c = 2.0 * k * Vector2.Dot(coefB, coefC);
        double offset = -a * By_3;

        double p = (3.0 * b - a * a) * By_3;
        double s = (2.0 * a * a * a - 9.0 * a * b + 27 * c) * By_54;
        double t = p * By_3;
        double delta = s * s + t * t * t;

        double SecondeDerivative(double x)
        {
            //x = (x < 0) ? 0.0 : ((x > 1) ? 1.0 : x);
            return 3.0 * x * x + 2.0 * a * x + b;
        }

        List<float> roots = new List<float>();
        double r1, r2, r3;

        double Cbrt(double v)
        {
            double sign = Math.Sign(v);
            return sign * Math.Pow(Math.Abs(v), By_3);
        }

        if (delta >= 0.0)
        {
            delta = Math.Sqrt(delta);
            double t1 = -s + delta;
            double t2 = -s - delta;
            r1 = Cbrt(t1) + Cbrt(t2) + offset;
            //r1 = r1 < 0 ? 0 : r1 > 1 ? 1 : r1;
            double d1 = SecondeDerivative(r1);
            if (d1 >= 0) roots.Add((float)r1);
        }
        else
        {
            double r = Math.Sqrt(s * s - delta);
            double tau = 2 * Math.Pow(r, 1.0 / 3.0);
            double omega = Math.Atan(Math.Tan(-Math.Sqrt(-delta) / s)) * By_3;
            r1 = tau * Math.Cos(omega) + offset;
            r2 = tau * Math.Cos(omega + TwoPI_3) + offset;
            r3 = tau * Math.Cos(omega + FourPI_3) + offset;

            //r1 = r1 < 0 ? 0 : r1 > 1 ? 1 : r1;
            //r2 = r2 < 0 ? 0 : r2 > 1 ? 1 : r2;
            //r3 = r3 < 0 ? 0 : r3 > 1 ? 1 : r3;

            double d1 = SecondeDerivative(r1);
            double d2 = SecondeDerivative(r2);
            double d3 = SecondeDerivative(r3);
            if (d1 >= 0) roots.Add((float)r1);
            if (d2 >= 0) roots.Add((float)r2);
            if (d3 >= 0) roots.Add((float)r3);
        }

        return roots.ToArray();

        /*
        Vector2 coefA = +1 * p0 - 2 * p1 + p2;
        Vector2 coefB = -2 * p0 + 2 * p1;
        Vector2 coefC = p0;

        double m = coefA.sqrMagnitude;
        double n = Vector2.Dot(coefA, coefB);
        double o = coefB.sqrMagnitude + 2 * Vector2.Dot(coefA, coefC) - Vector2.Dot(coefA, point);
        double p = 2 * Vector2.Dot(coefB, coefC) - Vector2.Dot(coefB, point);
        //double q = coefC.sqrMagnitude + point.sqrMagnitude - Vector2.Dot(coefC, point);

        /// Cardano's Method

        double R = (m * n * o - m * m * p - n * n * n) / (8 * m * m * m);
        double Q = (2 * m * o - 3 * n * n) / (12 * m * m);

        double phi = System.Math.Sqrt(Q * Q * Q + R * R);

        if (phi == float.NaN) throw new System.Exception("(phi == NaN)");

        double S = Cbrt(R + phi);
        double T = Cbrt(R - phi);

        double rho = n / (2 * m);

        double realPart = -(S + T) * 0.5 - rho;
        double imaginaryPart = 0.86602540378443864676372317075294f * (S - T); /// (3^(1/3)) / 2
        if (imaginaryPart < MY_EPSILON) throw new System.Exception("Curve (" + curveIndex + ") has more tha one real root! (imaginaryPart == 0)");

        double r1 = S + T - rho;
        /// Ignoring the imaginary part, for now;
        double r2 = realPart; /// + i * imaginaryPart;
        double r3 = realPart; /// - i * imaginaryPart;

        double SecondeDerivative(double t)
        {
            return 12 * m * t * t + 12 * n * t + 2 * o;
        }

        List<float> roots = new List<float>();
        if (r1 >= 0 && r1 <= 1 && SecondeDerivative(r1) >= 0) roots.Add((float)r1);
        if (r2 >= 0 && r2 <= 1 && SecondeDerivative(r2) >= 0) roots.Add((float)r2);
        if (r3 >= 0 && r3 <= 1 && SecondeDerivative(r3) >= 0) roots.Add((float)r3);
        return roots.ToArray();
        */
    }

    public static double Cbrt(double n)
    {
        if (n < 0) return -System.Math.Pow(-n, 1.0 / 3.0);
        else return System.Math.Pow(n, 1.0 / 3.0);
    }
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class Polyline2D : RenderableLine<Vector2>
{
    public Polyline2D(Color lineColor, Color vertexColor) : base(lineColor, vertexColor) { }
    //{
    //    CanvasPlaneNormal = -Vector3.forward; /// Camera looking at the forward (+Z) axis. Points laid in the XY plane.
    //}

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

    public override void UpdateMeshes(float vertexSize)
    {
        line.Mesh = RenderableObject.CreateLineMesh(vertexList);
        vertices.Mesh = RenderableObject.CreateVertexMesh(vertexList, /*CanvasPlaneNormal,*/ vertexSize, 1f, PrimitiveType.Sphere);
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