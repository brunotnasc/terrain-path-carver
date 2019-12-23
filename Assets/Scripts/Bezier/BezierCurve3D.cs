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
        //Vector3[] coefs = GetCoefficients(curveIndex);
        List<float> infPts = new List<float>();
        try { infPts.AddRange(GetInflectionPointsXZPlane(curveIndex)); } catch (System.Exception) { }
        try { infPts.AddRange(GetInflectionPointsYAxis(curveIndex)); } catch (System.Exception) { }
        //try { infPts.AddRange(GetInflectionPoints(coefs[0].XY(), coefs[1].XY(), coefs[2].XY())); } catch (System.Exception) { }
        //try { infPts.AddRange(GetInflectionPoints(coefs[0].XZ(), coefs[1].XZ(), coefs[2].XZ())); } catch (System.Exception) { }
        //try { infPts.AddRange(GetInflectionPoints(coefs[0].YZ(), coefs[1].YZ(), coefs[2].YZ())); } catch (System.Exception) { }
        return infPts.ToArray();
    }

    public override int SplitCurveAtInflectionPoint(int curveIndex)
    {
        //float[] infPts = GetInflectionPointsXZPlane(curveIndex);

        List<float> infPts = new List<float>();
        try { infPts.AddRange(GetInflectionPointsXZPlane(curveIndex)); } catch (System.Exception) { }
        if (infPts.Count > 1) throw new System.Exception("There should be only one inflection point! (XZ)");
        try { infPts.AddRange(GetInflectionPointsYAxis(curveIndex)); } catch (System.Exception) { }
        if (infPts.Count > 2) throw new System.Exception("There should be only one inflection point! (Y)");





        //float t; // = infPts.Length > 1 ? ((infPts[0] + infPts[1]) * 0.5f) : infPts[0];
        //int splits = 0;
        //if (infPts.Length > 1)
        //{
        //    Debug.LogError("There should be only one inflection point! (XZ)");
        //    t = (infPts[0] + infPts[1]) * 0.5f;
        //    SplitCurveAt(curveIndex, t);
        //    splits++;
        //}
        //else if (infPts.Length > 0)
        //{
        //    t = infPts[0];
        //    SplitCurveAt(curveIndex, t);
        //    splits++;
        //}

        //for (int i = curveIndex; i <= (curveIndex + splits); i++)
        //{
        //    infPts = GetInflectionPointsYAxis(i);
        //    if (infPts.Length > 1)
        //    {
        //        Debug.LogError("There should be only one inflection point! (Y)");
        //        t = (infPts[0] + infPts[1]) * 0.5f;
        //        SplitCurveAt(i, t);
        //        splits++;
        //    }
        //    else if (infPts.Length > 0)
        //    {
        //        t = infPts[0];
        //        SplitCurveAt(i, t);
        //        splits++;
        //    }
        //}

        SplitCurveAt(curveIndex, infPts[0]);

        if (infPts.Count > 1)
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


        return infPts.Count;

        /// 3D curve are split in the XZ plane by default, because all the inflection points (XZ, XY, YZ) would rarely coincide, anyway.
        //float[] infPts = GetInflectionPointsXZPlane(curveIndex);
        //float t = infPts.Length > 1 ? ((infPts[0] + infPts[1]) * 0.5f) : infPts[0];
        //SplitCurveAt(curveIndex, t);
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
            catch (System.Exception) { } //tmpCubic.SplitCurveAt(i * 2, 0.5f); }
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

            float dA = -(prevHandle - vertex).XZ().magnitude;
            float dB = (nextHandle - vertex).XZ().magnitude;

            Vector2 A = (new Vector2(dA, prevHandle.y - vertex.y)).normalized;
            Vector2 B = (new Vector2(dB, nextHandle.y - vertex.y)).normalized;

            float AxB = MathUtils.Cross2D(A, B);
            if (System.Math.Abs(AxB) < MY_EPSILON)
            {
                /// Handles are aligned
                continue;
            }

            float angleA = Mathf.Acos(-A.x) * Mathf.Sign(-A.y);
            float angleB = Mathf.Acos(-B.x) * Mathf.Sign(-B.y);
            float yB = Mathf.Tan(angleB) * dA;
            float yA = Mathf.Tan(angleA) * dB;
            //prevHandle.y = (prevHandle.y + yB) * 0.5f;
            //nextHandle.y = (nextHandle.y + yA) * 0.5f;

            nextHandle.y = vertex.y + yA;

            //handleList[i] = prevHandle;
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