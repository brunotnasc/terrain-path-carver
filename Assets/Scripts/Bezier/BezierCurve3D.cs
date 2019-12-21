using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 
/// </summary>
public class CubicBezierSpline3D : CubicBezierSpline
{
    #region CONSTRUCTORS
    public CubicBezierSpline3D(float smoothness, GeometricContinuity continuity) : base(smoothness, continuity) { }

    public CubicBezierSpline3D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
    : base(curveColor, controlPointColor, smoothness, continuity) { }
    #endregion

    public float[] GetInflectionPointsXZOnly(int curveIndex)
    {
        try
        {
            Vector3[] coefs = GetCoefficients(curveIndex);
            return GetInflectionPoints(coefs[0].XZ(), coefs[1].XZ(), coefs[2].XZ());
        }
        catch (System.Exception) { return new float[0]; }
    }

    public override float[] GetInflectionPoints(int curveIndex)
    {
        Vector3[] coefs = GetCoefficients(curveIndex);
        List<float> infPts = new List<float>();
        try { infPts.AddRange(GetInflectionPoints(coefs[0].XY(), coefs[1].XY(), coefs[2].XY())); } catch (System.Exception) { }
        try { infPts.AddRange(GetInflectionPoints(coefs[0].XZ(), coefs[1].XZ(), coefs[2].XZ())); } catch (System.Exception) { }
        try { infPts.AddRange(GetInflectionPoints(coefs[0].YZ(), coefs[1].YZ(), coefs[2].YZ())); } catch (System.Exception) { }
        return infPts.ToArray();
    }

    public override void SplitCurveAtInflectionPoint(int curveIndex)
    {
        /// 3D curve are split in the XZ plane by default, because all the inflection points (XZ, XY, YZ) would rarely coincide, anyway.
        float[] infPts = GetInflectionPointsXZOnly(curveIndex);
        float t = infPts.Length > 1 ? ((infPts[0] + infPts[1]) * 0.5f) : infPts[0];
        SplitCurveAt(curveIndex, t);
    }
}

/// <summary>
/// 
/// </summary>
public class QuadraticBezierSpline3D : QuadraticBezierSpline
{
    #region CONSTRUCTORS
    public QuadraticBezierSpline3D(float smoothness, GeometricContinuity continuity) : base(smoothness, continuity) { }

    public QuadraticBezierSpline3D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
        : base(curveColor, controlPointColor, smoothness, continuity) { }

    public QuadraticBezierSpline3D(CubicBezierSpline3D cubicSpline, Color curveColor, Color controlPointColor) : base(cubicSpline, curveColor, controlPointColor) { }

    public QuadraticBezierSpline3D(CubicBezierSpline3D cubicSpline) : base(cubicSpline, cubicSpline.CurveColor, cubicSpline.VertexColor) { }
    #endregion

    protected override void ConvertCubicToQuadratic(CubicBezierSpline cubicSpline)
    {
        CubicBezierSpline3D tmpCubic = new CubicBezierSpline3D(cubicSpline.CurveColor, cubicSpline.VertexColor, cubicSpline.smoothness, cubicSpline.continuity);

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
                Vector2 newHandle = DeriveHandleFromCubicCurve2D(p0.XZ(), p1.XZ(), p2.XZ(), p3.XZ());
                handleList.Add(new Vector3(newHandle.x, (p1.y + p2.y) * 0.5f, newHandle.y));
            }
            catch (System.Exception)
            {
                handleList.Add((p1 + p2) * 0.5f);
            }
        }

        FixHandleHeights();
    }

    private void FixHandleHeights()
    {
        for (int i = 0; i < (vertexList.Count - 2); i++)
        {
            Vector3 vertex = vertexList[i + 1];
            Vector3 prevHandle = handleList[i];
            Vector3 nextHandle = handleList[i + 1];

            float dA = (vertex - prevHandle).XZ().magnitude;
            float dB = (nextHandle - vertex).XZ().magnitude;

            Vector2 A = (new Vector2(dA, vertex.y - prevHandle.y)).normalized;
            Vector2 B = (new Vector2(dB, nextHandle.y - vertex.y)).normalized;

            float AxB = MathUtils.Cross2D(A, B);
            if (System.Math.Abs(AxB) < MY_EPSILON)
            {
                /// Handles are aligned
                continue;
            }

            float acos = Mathf.Acos(A.x);
            float yA = Mathf.Tan(acos * Mathf.Sign(A.y)) * dB;
            nextHandle.y = vertex.y + yA;
            handleList[i + 1] = nextHandle;
        }
    }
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
        line.mesh = RenderableObject.CreateLineMesh(vertexList);
        vertex.mesh = RenderableObject.CreateVertexMesh(vertexList, /*CanvasPlaneNormal,*/ vertexSize, 1f, PrimitiveType.Sphere);
    }
}