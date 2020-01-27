using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

/// <summary>
/// 
/// </summary>
public class CubicBezierSpline3D : CubicBezierSpline
{
    #region CONSTRUCTORS
    public CubicBezierSpline3D(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity continuity) : base(smoothness, maxLateralInclination, inclinationMultiplier, continuity) { }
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

        /// Projects the curve onto the plane defined by the chord and the Y-axis.
        Vector3 u = (p3 - p0).normalized;
        MathUtils.Matrix3x2 mat = new MathUtils.Matrix3x2(u, Vector3.up);
        Vector2 a = Vector2.zero;
        Vector2 b = (p1 - p0) * mat;
        Vector2 c = (p2 - p0) * mat;
        Vector2 d = (p3 - p0) * mat;

        try
        {
            Vector2[] coefs = GetCoefficients(a, b, c, d).Select(coef => coef.XY()).ToArray();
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
            if (infPts[i] < Threshold || infPts[i] > (1f - Threshold))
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

    public override Rect GetRect(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromCubicBezier(p[0].x, p[1].x, p[2].x, p[3].x);
        Vector2 z = BezierUtils.GetMinMaxFromCubicBezier(p[0].z, p[1].z, p[2].z, p[3].z);
        Vector2 min = new Vector2(x.x, z.x);
        Vector2 max = new Vector2(x.y, z.y);
        return new Rect(min, max - min); /// XZ plane
    }

    public override Bounds GetBounds(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromCubicBezier(p[0].x, p[1].x, p[2].x, p[3].x);
        Vector2 y = BezierUtils.GetMinMaxFromCubicBezier(p[0].y, p[1].y, p[2].y, p[3].y);
        Vector2 z = BezierUtils.GetMinMaxFromCubicBezier(p[0].z, p[1].z, p[2].z, p[3].z);
        Vector3 min = new Vector3(x.x, y.x, z.x);
        Vector3 max = new Vector3(x.y, y.y, z.y);
        Vector3 size = max - min;
        return new Bounds(min + size * 0.5f, size);
    }
}

/// <summary>
/// 
/// </summary>
public class QuadraticBezierSpline3D : QuadraticBezierSpline
{
    #region CONSTRUCTORS
    public QuadraticBezierSpline3D(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity continuity) : base(smoothness, maxLateralInclination, inclinationMultiplier, continuity) { }

    public QuadraticBezierSpline3D(CubicBezierSpline3D cubicSpline) : base(cubicSpline) { }
    #endregion

    public override void ConvertCubicToQuadratic(CubicBezierSpline cubicSpline)
    {
        CubicBezierSpline3D tmpCubic = new CubicBezierSpline3D(cubicSpline.smoothness, cubicSpline.maxLateralInclination, cubicSpline.inclinationMultiplier, cubicSpline.continuity);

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
            Vector4 p0 = tmpCubic.vertexList[i];
            Vector4 p1 = tmpCubic.handleList[i * 2];
            Vector4 p2 = tmpCubic.handleList[i * 2 + 1];
            Vector4 p3 = tmpCubic.vertexList[i + 1];
            float curvature = tmpCubic.Evaluate(i, 0.5f).w;

            try
            {
                Vector2 newHandle = DeriveHandleFromCubicCurve2D(p0.XZ(), p1.XZ(), p2.XZ(), p3.XZ());
                handleList.Add(new Vector4(newHandle.x, (p1.y + p2.y) * 0.5f, newHandle.y, curvature));
            }
            catch (System.Exception)
            {
                Vector4 avgPoint = (p1 + p2) * 0.5f;
                avgPoint.w = curvature;
                handleList.Add(avgPoint);
            }
        }

        SmoothHandleHeights(5);
    }

    private void SmoothHandleHeights(int steps)
    {
        for (int k = 0; k < steps; k++)
        {
            for (int i = 1; i < CurveCount; i += 2)
                AlignHandlesYAxis(i);

            for (int i = 2; i < CurveCount; i += 2)
                AlignHandlesYAxis(i);
        }
    }

    public void AlignHandlesYAxis(int vertexIndex)
    {
        Vector3 sharedAnchor = vertexList[vertexIndex];
        Vector3 handleA = handleList[vertexIndex - 1]; /// Previous handle
        Vector3 handleB = handleList[vertexIndex]; /// Next handle

        float dA = (handleA - sharedAnchor).XZ().magnitude;
        float dB = (handleB - sharedAnchor).XZ().magnitude;

        Vector2 A = (new Vector2(-dA, handleA.y - sharedAnchor.y)).normalized;
        Vector2 B = (new Vector2(dB, handleB.y - sharedAnchor.y)).normalized;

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

        handleA.y = sharedAnchor.y + yA;
        handleB.y = sharedAnchor.y + yB;

        handleList[vertexIndex - 1] = handleA;
        handleList[vertexIndex] = handleB;
    }

    public override Rect GetRect(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].x, p[1].x, p[2].x);
        Vector2 z = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].z, p[1].z, p[2].z);
        Vector2 min = new Vector2(x.x, z.x);
        Vector2 max = new Vector2(x.y, z.y);
        return new Rect(min, max - min); /// XY plane
    }

    public override Bounds GetBounds(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4[] p = GetControlPoints(curveIndex);
        Vector2 x = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].x, p[1].x, p[2].x);
        Vector2 y = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].y, p[1].y, p[2].y);
        Vector2 z = BezierUtils.GetMinMaxFromQuadraticBezier(p[0].z, p[1].z, p[2].z);
        Vector3 min = new Vector3(x.x, y.x, z.x);
        Vector3 max = new Vector3(x.y, y.y, z.y);
        Vector3 size = max - min;
        return new Bounds(min + size * 0.5f, size);
    }
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class Polyline3D : RenderableLine<Vector3>
{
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

    public override void UpdateMeshes(float pointSize, float sampleDistance)
    {
        vertex.mesh = MeshGenerator.CreatePointMesh(vertexList, pointSize, MeshGenerator.PointShape.Sphere);
        line.mesh = MeshGenerator.CreateLineMesh(vertexList);
    }
}