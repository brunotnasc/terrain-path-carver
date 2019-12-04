using System.Collections.Generic;
using UnityEngine;
using System.Linq;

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
            Vector2 current = Evaluate(i, GetCurveRoots(i, point)[0]);
            float sqrDistance = (point - current).sqrMagnitude;
            if (sqrDistance < minSqrDistance)
            {
                closest = current;
                minSqrDistance = sqrDistance;
            }
        }

        return closest;
    }

    public float[] GetCurveRoots(int curveIndex, Vector2 point)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex];
        Vector2 p2 = vertexList[curveIndex + 1];

        Vector2 coefA = +1 * p0 - 2 * p1 + p2;
        Vector2 coefB = -2 * p0 + 2 * p1;
        Vector2 coefC = p0;

        float m = coefA.sqrMagnitude;
        float n = Vector2.Dot(coefA, coefB);
        float o = coefB.sqrMagnitude + 2 * Vector2.Dot(coefA, coefC);
        float p = 2 * Vector2.Dot(coefB, coefC);
        float q = coefC.sqrMagnitude;

        /// Cardano's Method

        float R = (m * n * o - m * m * p - n * n * n) / (8 * m * m * m);
        float Q = 0.1875f * (2 * m * o - 3 * n * n) / (m * m); /// 0.1875 = 3 / 16

        float phi = Mathf.Sqrt(Q * Q * Q + R * R);

        if (phi == float.NaN) throw new System.Exception("(phi == NaN)");

        float S = Mathf.Pow(R + phi, 1 / 3f);
        float T = Mathf.Pow(R - phi, 1 / 3f);

        float rho = n / (2 * m);

        float realPart = -(S + T) * 0.5f - rho;
        float imaginaryPart = 0.86602540378443864676372317075294f * (S - T); /// (3^(1/3)) / 2
        if (imaginaryPart < 0.000001f) throw new System.Exception("Curve (" + curveIndex + ") has more tha one real root! (imaginaryPart == 0)");

        float r1 = S + T - rho;
        /// Ignoring the imaginary part, for now;
        float r2 = realPart; /// + i * imaginaryPart;
        float r3 = realPart; /// - i * imaginaryPart;

        float SecondeDerivative(float t)
        {
            return 12 * m * t * t + 12 * n * t + 2 * o;
        }

        List<float> roots = new List<float>();
        if (SecondeDerivative(r1) >= 0) roots.Add(r1);
        if (SecondeDerivative(r2) >= 0) roots.Add(r2);
        if (SecondeDerivative(r3) >= 0) roots.Add(r3);
        return roots.ToArray();
    }
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class Polyline2D : RenderableLine<Vector2D>
{
    public Polyline2D(Color lineColor, Color vertexColor) : base(lineColor, vertexColor)
    {
        CanvasPlaneNormal = -Vector3.forward; /// Camera looking at the forward (+Z) axis. Points laid in the XY plane.
    }

    public override void PushVertex(Vector2D vertex)
    {
        vertexList.Add(vertex);
    }

    public override void InsertVertex(int index, Vector2D vertex)
    {
        vertexList.Insert(index, vertex);
    }

    public override Vector2D PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override Vector2D RemoveVertex(int index)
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
        vertices.Mesh = RenderableObject.CreateVertexMesh(vertexList, CanvasPlaneNormal, vertexSize, 1f, PrimitiveType.Sphere);
    }
}