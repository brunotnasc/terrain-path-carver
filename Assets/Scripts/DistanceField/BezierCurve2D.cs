using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class CubicBezierSpline2D : GenericBezierSpline<Vector2D>
{
    public Color InflectionPointsColor { get => inflectionPoints.Color; set => inflectionPoints.Color = value; }
    public bool RenderInflectionPoints { get; set; } = true;

    private readonly RenderableObject inflectionPoints;

    public CubicBezierSpline2D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
    : base(curveColor, controlPointColor, smoothness, 3, continuity)
    {
        inflectionPoints = new RenderableObject(VertexColor * 1f, true);
    }

    public override Vector2D Evaluate(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex * 2];
        Vector2 p2 = handleList[curveIndex * 2 + 1];
        Vector2 p3 = vertexList[curveIndex + 1];

        float u = (1f - t);
        return
            u * u * u * p0 + /// (1 - t)^3
            3 * t * u * u * p1 + /// 3t * (1 - t)^2
            3 * t * t * u * p2 + /// 3t^2 * (1 - t)
            t * t * t * p3;  /// t^3
    }

    public Vector2 GetInflectionPointParameter(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex * 2];
        Vector2 p2 = handleList[curveIndex * 2 + 1];
        Vector2 p3 = vertexList[curveIndex + 1];

        Vector2 a = -1 * p0 + 3 * p1 - 3 * p2 + p3;
        Vector2 b = 3 * p0 - 6 * p1 + 3 * p2;
        Vector2 c = -3 * p0 + 3 * p1;

        float A = 6 * (a.y * b.x - a.x * b.y);
        float B = 6 * (a.y * c.x - a.x * c.y);
        float C = 2 * (b.y * c.x - b.x * c.y);

        if (Mathf.Abs(A) < 0.000001f) throw new System.Exception("Curve doesn't have roots! (A == 0)");

        float delta = B * B - 4 * A * C;

        if (delta < 0) throw new System.Exception("Curve doesn't have real roots! (delta < 0)");

        float deltaSqrt = Mathf.Sqrt(delta);
        float r1 = (-1 * B - deltaSqrt) / (2 * A);
        float r2 = (-1 * B + deltaSqrt) / (2 * A);
        r1 = (r1 <= 0 || r1 >= 1) ? -1 : r1;
        r2 = (r2 <= 0 || r2 >= 1) ? -1 : r2;

        if (r1 < 0 && r2 < 0) throw new System.Exception("Curve doesn't have roots in the interval ]0,1[!");

        return new Vector2(r1, r2);
    }

    protected override void UpdateHandles(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 lineSeg = (vertexList[curveIndex + 1] - vertexList[curveIndex]);
        Vector2 prevDir = curveIndex > 0 ? (vertexList[curveIndex] - vertexList[curveIndex - 1]) : lineSeg;
        Vector2 nextDir = curveIndex < (vertexList.Count - 2) ? (vertexList[curveIndex + 2] - vertexList[curveIndex + 1]) : lineSeg;

        float prevHandleDistance = (Continuity == GeometricContinuity.G2 && curveIndex > 0) ?
            (vertexList[curveIndex] - vertexList[curveIndex - 1]).magnitude * Smoothness * 0.5f :
            float.PositiveInfinity;
        float nextHandleDistance = (Continuity == GeometricContinuity.G2 && curveIndex < (vertexList.Count - 2)) ?
            (vertexList[curveIndex + 2] - vertexList[curveIndex + 1]).magnitude * Smoothness * 0.5f :
            float.PositiveInfinity;

        float handleDistance = lineSeg.magnitude * Smoothness * 0.5f;
        handleList[curveIndex * 2] = vertexList[curveIndex] + (lineSeg + prevDir).normalized * Mathf.Min(prevHandleDistance, handleDistance);
        handleList[curveIndex * 2 + 1] = vertexList[curveIndex + 1] - (lineSeg + nextDir).normalized * Mathf.Min(nextHandleDistance, handleDistance);
    }

    public override void UpdateMeshes(float radius, int resolution)
    {
        base.UpdateMeshes(radius, resolution);

        inflectionPoints.Mesh = null;

        if (vertexList.Count > 1)
        {
            List<Vector3> inflectionPointsVertexList = new List<Vector3>(vertexList.Count - 1);
            for (int i = 0; i < (vertexList.Count - 1); i++)
            {
                try
                {
                    Vector2 inflections = GetInflectionPointParameter(i);
                    if (inflections.x > 0 && inflections.x < 1)
                        inflectionPointsVertexList.Add(Evaluate(i, inflections.x).Vector3);
                    if ((inflections.y > 0 && inflections.y < 1) && inflections.x != inflections.y) inflectionPointsVertexList.Add(Evaluate(i, inflections.y).Vector3);
                }
                catch (System.Exception) { }
            }

            if (inflectionPointsVertexList.Count > 0)
                inflectionPoints.Mesh = RenderableObject.CreateVertexMesh(inflectionPointsVertexList, CanvasPlaneNormal, radius, resolution, 0.5f, PrimitiveType.Cube);
        }
    }

    public override void Render()
    {
        base.Render();
        if (RenderInflectionPoints) inflectionPoints.RenderNow();
    }

    public override void SplitCurve(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex * 2];
        Vector2 p2 = handleList[curveIndex * 2 + 1];
        Vector2 p3 = vertexList[curveIndex + 1];
        float u = (1 - t);
        Vector2 q0 = p0 * u + t * p1;
        Vector2 q1 = p2 * u + t * p3;
        Vector2 r0 = p0 * u * u + 2 * t * u * p1 + t * t * p2;
        Vector2 r1 = p1 * u * u + 2 * t * u * p2 + t * t * p3;
        Vector2 s = Evaluate(curveIndex, t);

        int newCurveIndex = curveIndex + 1;
        /// Splitter vertex
        vertexList.Insert(newCurveIndex, s);
        /// First curve new handles
        handleList[curveIndex * 2] = q0;
        handleList[curveIndex * 2 + 1] = r0;
        /// Second curve new handles
        handleList.Insert(newCurveIndex * 2, r1);
        handleList.Insert(newCurveIndex * 2 + 1, q1);
    }
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class QuadraticBezierSpline2D : GenericBezierSpline<Vector2D>
{
    public QuadraticBezierSpline2D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
        : base(curveColor, controlPointColor, smoothness, 2, continuity) { }

    public QuadraticBezierSpline2D(CubicBezierSpline2D cubicSpline, Color curveColor, Color controlPointColor) : this(curveColor, controlPointColor, cubicSpline.Smoothness, cubicSpline.Continuity)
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
                Vector2 p = tmpCubic.GetInflectionPointParameter(i * 2);
                t = p.x > 0 ? p.x : p.y;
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
            handleList.Add(DeriveHandleFromCubicCurve(p0, p1, p2, p3));
        }
    }

    public QuadraticBezierSpline2D(CubicBezierSpline2D cubicSpline) : this(cubicSpline, cubicSpline.CurveColor, cubicSpline.VertexColor) { }

    private Vector2 DeriveHandleFromCubicCurve(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
    {
        Vector2 A = p0;
        Vector2 B = p1 - p0;
        Vector2 C = p3;
        Vector2 D = p2 - p3;

        if (Mathf.Abs(Cross2D(D, B)) < 0.000001f) throw new System.Exception("Can't derive handle from cubic curve! (D X B == 0)");

        float u = (Cross2D(B, C) + Cross2D(A, B)) / Cross2D(D, B);

        return C + u * D;
    }

    public override Vector2D Evaluate(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex];
        Vector2 p2 = vertexList[curveIndex + 1];

        float u = (1f - t);
        return
            u * u * p0 + /// (1 - t)^2
            2 * t * u * p1 + /// 2t * (1 - t)
            t * t * p2;  /// t^2
    }

    protected override void UpdateHandles(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 lineSeg = (vertexList[curveIndex + 1] - vertexList[curveIndex]);
        Vector2 prevDir = curveIndex > 0 ? (vertexList[curveIndex] - handleList[curveIndex - 1]) : lineSeg;
        Vector2 nextDir = curveIndex < (vertexList.Count - 2) ? (vertexList[curveIndex + 2] - 2 * vertexList[curveIndex + 1] + vertexList[curveIndex]) : lineSeg;

        float handleCollapsingFactor = Mathf.Max(0.25f, Mathf.Abs(Vector2.Dot(prevDir, nextDir)) / (prevDir.magnitude * nextDir.magnitude));
        float handleDistance = lineSeg.magnitude * Smoothness * handleCollapsingFactor;
        handleList[curveIndex] = vertexList[curveIndex] + (prevDir).normalized * handleDistance;
    }

    public override void SplitCurve(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex];
        Vector2 p2 = vertexList[curveIndex + 1];
        float u = (1 - t);
        Vector2 q0 = p0 * u + t * p1;
        Vector2 q1 = p1 * u + t * p2;
        Vector2 s = Evaluate(curveIndex, t);

        int newCurveIndex = curveIndex + 1;
        /// Splitter vertex
        vertexList.Insert(newCurveIndex, s);
        /// First curve new handle
        handleList[curveIndex] = q0;
        /// Second curve new handle
        handleList.Insert(newCurveIndex, q1);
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

    public override void UpdateMeshes(float radius, int resolution)
    {
        line.Mesh = RenderableObject.CreateLineMesh(vertexList);
        vertices.Mesh = RenderableObject.CreateVertexMesh(vertexList, CanvasPlaneNormal, radius, resolution, 1f, PrimitiveType.Sphere);
    }
}