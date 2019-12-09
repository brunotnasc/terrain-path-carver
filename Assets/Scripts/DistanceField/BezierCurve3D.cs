using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 
/// </summary>
public class CubicBezierSpline3D : CubicBezierSpline
{
    public CubicBezierSpline3D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
    : base(curveColor, controlPointColor, smoothness, continuity) { }

    public override float[] GetInflectionPointParameters(int curveIndex)
    {
        GetInflectionCoefficients(curveIndex, out Vector3 coefA, out Vector3 coefB, out Vector3 coefC);

        List<float> infPts = new List<float>();
        try { infPts.AddRange(GetRootsPlanar(coefA.XY(), coefB.XY(), coefC.XY())); } catch (System.Exception) { }
        try { infPts.AddRange(GetRootsPlanar(coefA.XZ(), coefB.XZ(), coefC.XZ())); } catch (System.Exception) { }
        try { infPts.AddRange(GetRootsPlanar(coefA.YZ(), coefB.YZ(), coefC.YZ())); } catch (System.Exception) { }
        return infPts.ToArray();
    }

    public float[] GetInflectionPointParametersXZOnly(int curveIndex)
    {
        GetInflectionCoefficients(curveIndex, out Vector3 coefA, out Vector3 coefB, out Vector3 coefC);

        List<float> infPts = new List<float>();
        try { infPts.AddRange(GetRootsPlanar(coefA.XZ(), coefB.XZ(), coefC.XZ())); } catch (System.Exception) { }
        return infPts.ToArray();
    }

    public override void SplitCurveAtInflectionPoint(int curveIndex)
    {
        float[] infPts = GetInflectionPointParametersXZOnly(curveIndex);
        /// Gets the most reoccurring inflection point
        float t = infPts.GroupBy(v => v).OrderByDescending(grp => grp.Count()).Select(grp => grp.Key).First();
        SplitCurveAt(curveIndex, t);
    }
}

/// <summary>
/// 
/// </summary>
public class QuadraticBezierSpline3D : QuadraticBezierSpline
{
    public QuadraticBezierSpline3D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
        : base(curveColor, controlPointColor, smoothness, continuity) { }

    public QuadraticBezierSpline3D(CubicBezierSpline3D cubicSpline, Color curveColor, Color controlPointColor) : base(cubicSpline, curveColor, controlPointColor) { }

    public QuadraticBezierSpline3D(CubicBezierSpline3D cubicSpline) : base(cubicSpline, cubicSpline.CurveColor, cubicSpline.VertexColor) { }

    protected override void ConvertCubicToQuadratic(CubicBezierSpline cubicSpline)
    {
        CubicBezierSpline3D tmpCubic = new CubicBezierSpline3D(cubicSpline.CurveColor, cubicSpline.VertexColor, cubicSpline.Smoothness, cubicSpline.Continuity);

        tmpCubic.vertexList.AddRange(cubicSpline.vertexList);
        tmpCubic.handleList.AddRange(cubicSpline.handleList);

        int curveCount = tmpCubic.vertexList.Count - 1;
        for (int i = 0; i < curveCount; i++)
        {
            /// Times 2 because the curves are being split in two, so the curve index is actually higher
            try { tmpCubic.SplitCurveAtInflectionPoint(i * 2); }
            /// If there are no inflection points, split at the middle
            catch (System.Exception) { tmpCubic.SplitCurveAt(i * 2, 0.5f); }
        }

        vertexList.AddRange(tmpCubic.vertexList);
        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            Vector3 p0 = tmpCubic.vertexList[i];
            Vector3 p1 = tmpCubic.handleList[i * 2];
            Vector3 p2 = tmpCubic.handleList[i * 2 + 1];
            Vector3 p3 = tmpCubic.vertexList[i + 1];
            try
            {
                Vector2 newHandle = DeriveHandleFromPlanarCubicCurve(p0.XZ(), p1.XZ(), p2.XZ(), p3.XZ());
                handleList.Add(new Vector3(newHandle.x, (p1.y + p2.y) * 0.5f, newHandle.y));
            }
            catch (System.Exception)
            {
                handleList.Add((p1 + p2) * 0.5f);
            }
        }
    }

    //private Vector3 DeriveHandleFromCubicCurve(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    //{
    //    Vector2 A = p0.XZ();
    //    Vector2 B = (p1 - p0).XZ();
    //    Vector2 C = p3.XZ();
    //    Vector2 D = (p2 - p3).XZ();

    //    if (Mathf.Abs(Cross2D(D, B)) < MY_EPSILON) throw new System.Exception("Can't derive handle from cubic curve! (D X B == 0)");

    //    float u = (Cross2D(B, C) + Cross2D(A, B)) / Cross2D(D, B);
    //    Vector2 xz = C + u * D;

    //    return new Vector3(xz.x, (p1.y + p2.y) * 0.5f, xz.y);
    //}
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class Polyline3D : RenderableLine<Vector3>
{
    public Polyline3D(Color lineColor, Color vertexColor) : base(lineColor, vertexColor) { }

    public override void PushVertex(Vector3 vertex)
    {
        vertexList.Add(vertex);
    }

    public override void InsertVertex(int index, Vector3 vertex)
    {
        vertexList.Insert(index, vertex);
    }

    public override Vector3 PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override Vector3 RemoveVertex(int index)
    {
        if (vertexList.Count == 0) throw new System.InvalidOperationException("Vertex List is empty!");
        Vector3 vertex = vertexList.Last();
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
}