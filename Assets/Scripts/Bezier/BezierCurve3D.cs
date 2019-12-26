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

    public float[] GetInflectionPointsXZPlane(int curveIndex)
    {
        try
        {
            Vector3[] coefs = GetCoefficients(curveIndex);
            return GetInflectionPoints(coefs[0].XZ(), coefs[1].XZ(), coefs[2].XZ());
        }
        catch (System.Exception) { return new float[0]; }
    }

    public float[] GetInflectionPointsYAxis(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];

        Vector3 u = (p3 - p0).normalized;
        MathUtils.Matrix3x2 mat = new MathUtils.Matrix3x2(u, Vector3.up);
        Vector2 a = Vector2.zero;
        Vector2 b = (p1 - p0) * mat;
        Vector2 c = (p2 - p0) * mat;
        Vector2 d = (p3 - p0) * mat;

        try
        {
            Vector2[] coefs = GetCoefficients(a, b, c, d);
            return GetInflectionPoints(coefs[0], coefs[1], coefs[2]);
        }
        catch (System.Exception) { return new float[0]; }
    }

    public override float[] GetInflectionPoints(int curveIndex)
    {
        List<float> infPts = new List<float>();
        try { infPts.AddRange(GetInflectionPointsXZPlane(curveIndex)); } catch (System.Exception) { }
        //try { infPts.AddRange(GetInflectionPointsYAxis(curveIndex)); } catch (System.Exception) { }

        /// Remove inflection points too close to each other or the anchors
        const float Threshold = 0.1f;
        List<int> toRemove = new List<int>();
        for (int i = 0; i < infPts.Count; i++)
        {
            if (Mathf.Abs(1f - infPts[i]) < Threshold)
                toRemove.Add(i);

            if (toRemove.Contains(i))
                continue;

            for (int j = i + 1; j < infPts.Count; j++)
            {
                if (toRemove.Contains(j))
                    continue;

                if (Mathf.Abs(infPts[i] - infPts[j]) < Threshold)
                    toRemove.Add(j);
            }
        }

        foreach (int i in toRemove)
            infPts.RemoveAt(i);

        return infPts.ToArray();
    }

    public override int SplitCurveAtInflectionPoint(int curveIndex)
    {
        float[] infPts = GetInflectionPoints(curveIndex);

        SplitCurveAt(curveIndex, infPts[0]);

        if (infPts.Length > 1)
        {
            if (infPts[1] < infPts[0])
            {
                SplitCurveAt(curveIndex, infPts[1] / infPts[0]);
            }
            else
            {
                SplitCurveAt(curveIndex + 1, (infPts[1] - infPts[0]) / (1f - infPts[0]));
            }
        }

        return infPts.Length;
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
        int splitCount = 0;
        for (int i = 0; i < curveCount; i++)
        {
            /// Times 2 because the curves are being split in two, so the curve index is actually higher
            try { splitCount += tmpCubic.SplitCurveAtInflectionPoint(i + splitCount); }
            /// If there are no inflection points, split at the middle
            catch (System.Exception) { tmpCubic.SplitCurveAt(i + splitCount, 0.5f); splitCount++; }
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
        for (int k = 0; k < 5; k++)
        {
            for (int i = 1; i < (vertexList.Count - 1); i += 2)
                AlignHandlesYAxis(i);

            for (int i = 2; i < (vertexList.Count - 1); i += 2)
                AlignHandlesYAxis(i);
        }
    }

    public void AlignHandlesYAxis(int vertexIndex)
    {
        Vector3 vertex = vertexList[vertexIndex];
        Vector3 handleA = handleList[vertexIndex - 1]; /// Previous handle
        Vector3 handleB = handleList[vertexIndex]; /// Next handle

        float dA = (handleA - vertex).XZ().magnitude;
        float dB = (handleB - vertex).XZ().magnitude;

        Vector2 A = (new Vector2(-dA, handleA.y - vertex.y)).normalized;
        Vector2 B = (new Vector2(dB, handleB.y - vertex.y)).normalized;

        float AxB = MathUtils.Cross2D(A, B);
        if (System.Math.Abs(AxB) < MY_EPSILON)
        {
            /// Handles are aligned
            return;
        }

        float angleA = Mathf.Acos(-A.x) * Mathf.Sign(-A.y);
        float angleB = Mathf.Acos(B.x) * Mathf.Sign(B.y);

        float theta = (angleA * dA + angleB * dB) / (dA + dB);

        float yA = Mathf.Tan(theta - Mathf.PI) * -dA;
        float yB = Mathf.Tan(theta) * dB;

        handleA.y = vertex.y + yA;
        handleB.y = vertex.y + yB;

        handleList[vertexIndex - 1] = handleA;
        handleList[vertexIndex] = handleB;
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