using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using RenderingConfig = RenderableObject.RenderingConfig;

public struct CurveRenderingConfig
{
    public RenderingConfig anchor;
    public RenderingConfig handle;
    public RenderingConfig curve;
    public RenderingConfig handleLine;
    public RenderingConfig controlPolygon;
    public RenderingConfig polyline;
    public RenderingConfig middlePoint;
    public RenderingConfig normal;
    public RenderingConfig inflectionPoint;
}

public enum GeometricContinuity { G0, G1, G2 };

/// <summary>
/// 
/// </summary>
public abstract class GenericBezierSpline : RenderableLine<Vector3>
{
    /// <summary>
    /// Used for floating point comparisons.
    /// </summary>
    protected const float MY_EPSILON = 0.000001f;

    public Color CurveColor { get => curve.color; set => curve.color = value; }
    public Color ControlPolygonColor { get => controlPolygon.color; set => controlPolygon.color = value; }
    public Color HandleColor { get => handle.color; set => handle.color = value; }
    public Color HandleLineColor { get => handleLine.color; set => handleLine.color = value; }
    public Color MiddlePointColor { get => middlePoint.color; set => middlePoint.color = value; }
    public Color TangentColor { get => tangent.color; set => tangent.color = value; }
    public Color NormalColor { get => normal.color; set => normal.color = value; }

    public readonly int Degree;
    public List<Vector3> handleList = new List<Vector3>();
    public List<float> curvatureList = new List<float>();
    public GeometricContinuity continuity;
    public float smoothness;

    public bool renderCurve = true;
    public bool renderControlPolygon;
    public bool renderHandle;
    public bool renderHandleLine;
    public bool renderMiddlePoint;
    public bool renderTangent;
    public bool renderNormal;

    public readonly RenderableObject curve;
    public readonly RenderableObject controlPolygon;
    public readonly RenderableObject handle;
    public readonly RenderableObject handleLine;
    public readonly RenderableObject middlePoint;
    public readonly RenderableObject tangent;
    public readonly RenderableObject normal;

    protected GenericBezierSpline(float smoothness, int degree, GeometricContinuity continuity) : base()
    {
        if (degree != 2 && degree != 3) throw new System.ArgumentException("Degree must be 2 or 3!");

        Degree = degree;
        this.smoothness = smoothness;
        this.continuity = continuity;

        curve = new RenderableObject(Color.white, true);
        controlPolygon = new RenderableObject(Color.white, true);
        handle = new RenderableObject(Color.white, true);
        handleLine = new RenderableObject(Color.white, true);
        middlePoint = new RenderableObject(Color.white, true);
        tangent = new RenderableObject(Color.white, true);
        normal = new RenderableObject(Color.white, true);

        //if (typeof(T) == typeof(Vector2))
        //{
        //    CanvasPlaneNormal = -Vector3.forward;
        //}
    }

    public abstract Vector3 Evaluate(int curveIndex, float t);

    public abstract void SplitCurveAt(int curveIndex, float t);

    /// <summary>
    /// https://pomax.github.io/bezierinfo/#curvature
    /// </summary>
    /// <param name="curveIndex">Index of the Bézier curve.</param>
    /// <param name="t">The parameter along the curve.</param>
    /// <returns>The signed curvature at the point defined by the parameter <paramref name="t"/>.</returns>
    protected abstract float GetCurvature(int curveIndex, float t);

    protected abstract Vector3 GetTangent(int curveIndex, float t);

    protected Vector3 GetNormal(int curveIndex, float t)
    {
        float c = GetCurvature(curveIndex, t);
        Vector3 n = Vector3.Cross(GetTangent(curveIndex, t), Vector3.up) * c;
        return n;
    }

    protected abstract Vector3[] GetCoefficients(int curveIndex);

    protected abstract void UpdateHandles(int curveIndex);

    /// <summary>
    /// Updates all handles.
    /// </summary>
    /// <param name="smoothness">Curve smoothness</param>
    public void UpdateHandles(float smoothness, GeometricContinuity g)
    {
        this.smoothness = smoothness;
        continuity = g;

        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            UpdateHandles(i);
        }
    }

    protected void UpdateCurvatures(int curveIndex)
    {
        float c0 = GetCurvature(curveIndex, 0f);
        float c1 = GetCurvature(curveIndex, 1f);

        if (curveIndex > 0)
        {
            float cPrev = GetCurvature(curveIndex - 1, 1f);
            //Debug.Assert(Mathf.Abs(prev - c0) < MY_EPSILON,
            //    string.Format("Wrong previous curvature at curves connection! ({0}) ({1} != {2}) ", curveIndex, prev, c0));

            float w = (vertexList[curveIndex + 1] - vertexList[curveIndex]).XZ().magnitude;
            float wPrev = (vertexList[curveIndex] - vertexList[curveIndex - 1]).XZ().magnitude;
            c0 = (c0 * w + cPrev * wPrev) / (w + wPrev);
        }

        curvatureList[curveIndex] = c0;
        curvatureList[curveIndex + 1] = c1;

        //if (curveIndex < (vertexList.Count - 2))
        //{
        //    float next = GetCurvature(curveIndex + 1, 0f);
        //    Debug.Assert(Mathf.Abs(next - c1) < MY_EPSILON,
        //        string.Format("Wrong next curvature at curves connection! ({0}) ({1} != {2}) ", curveIndex, next, c1));
        //}
    }

    /// <summary>
    /// Updates all normals.
    /// </summary>
    public void UpdateCurvatures()
    {
        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            UpdateCurvatures(i);
        }
    }

    /// <summary>
    /// Returns an array with all the control points in the correct sequence --- i.e., ANCHOR_0 - HANDLE(S) - ANCHOR_1 - HANDLE(S) - ... - ANCHOR_(n-1).
    /// </summary>
    /// <returns>Array of ordered control points.</returns>
    public Vector3[] GetControlPoints()
    {
        Vector3[] controlPoints = new Vector3[(vertexList.Count + handleList.Count)];

        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            int k = i * Degree;
            controlPoints[k] = vertexList[i]; /// First anchor
            controlPoints[k + 1] = handleList[i * (Degree - 1)]; /// Handle
            if (Degree == 3)
            {
                controlPoints[k + 2] = handleList[i * 2 + 1]; /// Second Handle
            }

            if (i == (vertexList.Count - 2)) /// Last
            {
                controlPoints[k + Degree] = vertexList[i + 1];
                Debug.Assert((k + Degree) == (controlPoints.Length - 1),
                    string.Format("Error generating the control points array! ({0} != {1})", (k + Degree), (controlPoints.Length - 1)));
            }
        }
        return controlPoints;
    }

    public override void PushVertex(Vector3 vertex)
    {
        vertexList.Add(vertex);
        curvatureList.Add(0f); /// Placeholder
        if (vertexList.Count > 1)
        {
            /// Add placeholder handles, for list allocation purposes.
            for (int i = 0; i < (Degree - 1); i++, handleList.Add(default)) ;
            /// Update the previous Bézier curve (if it exists) and newly create one.
            if (vertexList.Count > 2) UpdateHandles(vertexList.Count - 3); /// Previous
            UpdateHandles(vertexList.Count - 2); /// Current
        }
    }

    public override void InsertVertex(int index, Vector3 vertex)
    {
        vertexList.Insert(index, vertex);
        curvatureList.Insert(index, 0f); /// Placeholder
        if (vertexList.Count > 1)
        {
            /// Add placeholder handles, for list allocation purposes.
            for (int i = 0; i < (Degree - 1); i++, handleList.Insert(index * (Degree - 1), default)) ;
            /// Update the previous Bézier curve (if it exists), the newly create one, and the next (if it exists).
            if (index > 1) UpdateHandles(index - 2); /// Previous
            UpdateHandles(index - 1); /// Current
            if (index < (vertexList.Count - 1)) UpdateHandles(index); /// Next
        }
    }

    public override Vector3 PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override Vector3 RemoveVertex(int index)
    {
        if (vertexList.Count == 0) throw new System.InvalidOperationException("Vertex List is empty!");
        if (curvatureList.Count == 0) throw new System.InvalidOperationException("Curvature List is empty!");
        Vector3 vertex = vertexList[index];
        vertexList.RemoveAt(index);
        curvatureList.RemoveAt(index);
        if (vertexList.Count > 0)
        {
            /// Remove handles
            for (int i = 0; i < (Degree - 1) && index > 0; i++, handleList.RemoveAt((index - 1) * (Degree - 1))) ;
            /// Update the previous Bézier curve (if it exists), the newly create one, and the next (if it exists).
            if (index > 1) UpdateHandles(index - 2); /// Previous
            if (index > 0 && index <= (vertexList.Count - 1)) UpdateHandles(index - 1); /// Current
            if (index < (vertexList.Count - 1)) UpdateHandles(index); /// Next
        }
        return vertex;
    }

    public override void Clear()
    {
        vertexList.Clear();
        handleList.Clear();
    }

    protected void UpdateTangentsAndNormalsMesh(int samplesPerCurve, float size)
    {
        int count = (vertexList.Count - 1) * samplesPerCurve * 2;
        List<Vector3> tangentMeshVertexList = new List<Vector3>(count);
        List<int> tangentMeshIndices = new List<int>(count);
        List<Vector3> normalMeshVertexList = new List<Vector3>(count);
        List<int> normalMeshIndices = new List<int>(count);

        void AddTangentAndNormal(int i, float t)
        {
            Vector3 v = Evaluate(i, t);
            Vector3 tan = GetTangent(i, t);
            Vector3 n = (GetNormal(i, t) + Vector3.up).normalized;

            int index = tangentMeshVertexList.Count;

            /// Tangent
            tangentMeshVertexList.Add(v);
            tangentMeshVertexList.Add(v + tan * size);
            tangentMeshIndices.Add(index);
            tangentMeshIndices.Add(index + 1);
            /// Normal
            normalMeshVertexList.Add(v);
            normalMeshVertexList.Add(v + n * size);
            normalMeshIndices.Add(index);
            normalMeshIndices.Add(index + 1);
        }

        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            for (int j = 0; j < samplesPerCurve; j++)
            {
                float t = (float)j / samplesPerCurve;
                AddTangentAndNormal(i, t);
            }
        }
        AddTangentAndNormal(vertexList.Count - 2, 1f);

        tangent.mesh = RenderableObject.CreateMesh(tangentMeshVertexList, tangentMeshIndices.ToArray(), MeshTopology.Lines);
        normal.mesh = RenderableObject.CreateMesh(normalMeshVertexList, normalMeshIndices.ToArray(), MeshTopology.Lines);
    }

    public override void UpdateMeshes(float vertexSize)
    {
        const int CurveResolution = 50;

        vertex.mesh = null;
        handle.mesh = null;
        line.mesh = null;
        curve.mesh = null;
        controlPolygon.mesh = null;
        handleLine.mesh = null;
        middlePoint.mesh = null;
        tangent.mesh = null;
        normal.mesh = null;

        if (vertexList.Count == 0) return;

        vertex.mesh = RenderableObject.CreateVertexMesh(vertexList, /*CanvasPlaneNormal,*/ vertexSize, 1f, PrimitiveType.Sphere);

        if (vertexList.Count > 1)
        {
            const float Size = 5f;

            UpdateTangentsAndNormalsMesh(10, Size);

            List<Vector3> curveVertexList = new List<Vector3>((vertexList.Count - 1) * Degree + 1);
            List<Vector3> ctrlPolyVertexList = new List<Vector3>(vertexList.Count + handleList.Count);
            List<Vector3> middlePointsVertexList = new List<Vector3>(vertexList.Count - 1);

            for (int i = 0; i < (vertexList.Count - 1); i++)
            {
                middlePointsVertexList.Add(Evaluate(i, 0.5f));
                ctrlPolyVertexList.Add(vertexList[i]);
                ctrlPolyVertexList.Add(handleList[i * (Degree - 1)]);
                if (Degree == 3) ctrlPolyVertexList.Add(handleList[i * 2 + 1]);

                for (int j = 0; j < CurveResolution; j++)
                {
                    float ta = (float)j / CurveResolution;
                    float tb = (float)(j + 1) / CurveResolution;

                    Vector3 a = Evaluate(i, ta);
                    Vector3 b = Evaluate(i, tb);

                    curveVertexList.Add(a);
                    if (i < (vertexList.Count - 1)) curveVertexList.Add(b);
                }
            }
            ctrlPolyVertexList.Add(vertexList.Last());

            line.mesh = RenderableObject.CreateLineMesh(vertexList);
            curve.mesh = RenderableObject.CreateLineMesh(curveVertexList);
            controlPolygon.mesh = RenderableObject.CreateLineMesh(ctrlPolyVertexList);
            handle.mesh = RenderableObject.CreateVertexMesh(handleList, /*CanvasPlaneNormal,*/ vertexSize, 0.8f, PrimitiveType.Sphere);
            middlePoint.mesh = RenderableObject.CreateVertexMesh(middlePointsVertexList, /*CanvasPlaneNormal,*/ vertexSize, 0.35f, PrimitiveType.Capsule);

            /// Create handle lines mesh
            {
                List<Vector3> meshVertexList = new List<Vector3>((vertexList.Count - 1) * Degree + 1);
                int[] meshIndices = new int[(vertexList.Count - 1) * 4];
                for (int i = 0; i < (vertexList.Count - 1); i++)
                {
                    meshVertexList.Add(vertexList[i]);
                    meshVertexList.Add(handleList[i * (Degree - 1)]);
                    if (Degree == 3) meshVertexList.Add(handleList[i * 2 + 1]);

                    int j = i * 4;
                    int k = i * Degree;
                    meshIndices[j] = k;
                    meshIndices[j + 1] = k + 1;
                    meshIndices[j + 2] = k + Degree - 1;
                    meshIndices[j + 3] = k + Degree;
                }
                meshVertexList.Add(vertexList.Last());
                handleLine.mesh = RenderableObject.CreateMesh(meshVertexList, meshIndices, MeshTopology.Lines);
            }
        }
    }

    public override void Render()
    {
        base.Render();
        if (!isActive) return;
        if (renderControlPolygon && controlPolygon.mesh != null) controlPolygon.RenderNow(TRS);
        if (renderHandleLine && handleLine.mesh != null) handleLine.RenderNow(TRS);
        if (renderCurve && curve.mesh != null) curve.RenderNow(TRS);
        if (renderHandle && handle.mesh != null) handle.RenderNow(TRS);
        if (renderMiddlePoint && middlePoint.mesh != null) middlePoint.RenderNow(TRS);
        if (renderTangent && tangent.mesh != null) tangent.RenderNow(TRS);
        if (renderNormal && normal.mesh != null) normal.RenderNow(TRS);
    }

    public virtual CurveRenderingConfig GetRenderingConfig()
    {
        return new CurveRenderingConfig
        {
            anchor = new RenderingConfig(VertexColor, vertex.depthTest, renderVertex),
            handle = new RenderingConfig(HandleColor, handle.depthTest, renderHandle),
            curve = new RenderingConfig(CurveColor, curve.depthTest, renderCurve),
            handleLine = new RenderingConfig(HandleLineColor, handleLine.depthTest, renderHandleLine),
            controlPolygon = new RenderingConfig(ControlPolygonColor, controlPolygon.depthTest, renderControlPolygon),
            polyline = new RenderingConfig(LineColor, line.depthTest, renderLine),
            middlePoint = new RenderingConfig(MiddlePointColor, middlePoint.depthTest, renderMiddlePoint),
            normal = new RenderingConfig(NormalColor, normal.depthTest, renderNormal)
        };
    }

    public virtual void SetRenderingConfig(CurveRenderingConfig config)
    {
        /// Don't try to read this. It's not meant for humans.
        VertexColor = config.anchor.color; renderVertex = config.anchor.render; vertex.depthTest = config.anchor.depthTest;
        HandleColor = config.handle.color; renderHandle = config.handle.render; handle.depthTest = config.handle.depthTest;
        CurveColor = config.curve.color; renderCurve = config.curve.render; curve.depthTest = config.curve.depthTest;
        HandleLineColor = config.handleLine.color; renderHandleLine = config.handleLine.render; handleLine.depthTest = config.handleLine.depthTest;
        ControlPolygonColor = config.controlPolygon.color; renderControlPolygon = config.controlPolygon.render; controlPolygon.depthTest = config.controlPolygon.depthTest;
        LineColor = config.polyline.color; renderLine = config.polyline.render; line.depthTest = config.polyline.depthTest;
        MiddlePointColor = config.middlePoint.color; renderMiddlePoint = config.middlePoint.render; middlePoint.depthTest = config.middlePoint.depthTest;
        NormalColor = config.normal.color; renderNormal = config.normal.render; normal.depthTest = config.normal.depthTest;
    }

    protected void ValidateCurveIndex(int curveIndex)
    {
        if (curveIndex < 0 || curveIndex >= (vertexList.Count - 1))
            throw new System.ArgumentException(string.Format("Curve Index ({0}) out of the range [{1}, {2}]!", curveIndex, 0, (vertexList.Count - 1)));
    }

    protected void ValidateParameterValue(float t)
    {
        if (t < 0 || t > 1)
            throw new System.ArgumentException(string.Format("Curve Parameter ({0}) out of the range [0, 1]!", t));
    }
}

/// <summary>
/// 
/// </summary>
public abstract class CubicBezierSpline : GenericBezierSpline
{
    public Color InflectionPointColor { get => inflectionPoint.color; set => inflectionPoint.color = value; }

    public bool renderInflectionPoint;

    public readonly RenderableObject inflectionPoint;

    #region CONSTRUCTORS
    protected CubicBezierSpline(float smoothness, GeometricContinuity continuity) : base(smoothness, 3, continuity)
    {
        inflectionPoint = new RenderableObject(Color.white, true);
    }
    #endregion

    public override CurveRenderingConfig GetRenderingConfig()
    {
        CurveRenderingConfig config = base.GetRenderingConfig();
        config.inflectionPoint = new RenderingConfig(InflectionPointColor, inflectionPoint.depthTest, renderInflectionPoint);
        return config;
    }

    public override void SetRenderingConfig(CurveRenderingConfig config)
    {
        base.SetRenderingConfig(config);
        InflectionPointColor = config.inflectionPoint.color; renderInflectionPoint = config.inflectionPoint.render; inflectionPoint.depthTest = config.inflectionPoint.depthTest;
    }

    public override Vector3 Evaluate(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];

        float u = (1f - t);
        return
            u * u * u * p0 + /// (1 - t)^3
            3 * t * u * u * p1 + /// 3t * (1 - t)^2
            3 * t * t * u * p2 + /// 3t^2 * (1 - t)
            t * t * t * p3;  /// t^3
    }

    protected override Vector3 GetTangent(int curveIndex, float t)
    {
        Vector3[] coefs = GetCoefficients(curveIndex);
        Vector3 tan = (3f * coefs[0] * t + 2f * coefs[1]) * t + coefs[2]; /// f'(t) = 3At^2 + 2Bt + C /// tangent
        return tan.normalized;
    }

    protected override float GetCurvature(int curveIndex, float t)
    {
        Vector2[] coefs = GetCoefficients(curveIndex).Select(coef => coef.XZ()).ToArray(); /// XZ plane

        Vector2 dt = (3f * coefs[0] * t + 2f * coefs[1]) * t + coefs[2]; /// f'(t) = 3At^2 + 2Bt + C
        Vector2 ddt = 6f * coefs[0] * t + 2f * coefs[1]; /// f''(t) = 6At + 2B
        float m = dt.magnitude;
        return MathUtils.Cross2D(dt, ddt) / (m * m * m);
    }

    protected override Vector3[] GetCoefficients(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];
        return GetCoefficients(p0, p1, p2, p3);
    }

    protected Vector3[] GetCoefficients(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        Vector3 coefA = 3 * (p1 - p2) + p3 - p0;
        Vector3 coefB = 3 * (p0 - 2 * p1 + p2);
        Vector3 coefC = 3 * (p1 - p0);
        return new Vector3[] { coefA, coefB, coefC, p0 };
    }

    /// <summary>
    /// http://www.caffeineowl.com/graphics/2d/vectorial/cubic-inflexion.html
    /// </summary>
    protected float[] GetInflectionPoints(Vector2 coefA, Vector2 coefB, Vector2 coefC)
    {
        /// f'(t) X f''(t) = 0   =>   At^2 + Bt + C = 0
        float A = 6 * MathUtils.Cross2D(coefB, coefA); ///(coefA.y * coefB.x - coefA.x * coefB.y);
        float B = 6 * MathUtils.Cross2D(coefC, coefA); ///(coefA.y * coefC.x - coefA.x * coefC.y);
        float C = 2 * MathUtils.Cross2D(coefC, coefB); ///(coefB.y * coefC.x - coefB.x * coefC.y);

        if (Mathf.Abs(A) < MY_EPSILON) throw new System.Exception("Curve doesn't have roots! (A == 0)");

        float delta = B * B - 4 * A * C;

        if (delta < 0) throw new System.Exception("Curve doesn't have real roots! (delta < 0)");
        /// if delta == 0, the curve forms a cusp/corner

        float deltaSqrt = Mathf.Sqrt(delta);
        float r1 = (-1 * B - deltaSqrt) / (2 * A);
        float r2 = (-1 * B + deltaSqrt) / (2 * A);
        r1 = (r1 <= 0 || r1 >= 1) ? -1 : r1;
        r2 = (r2 <= 0 || r2 >= 1) ? -1 : r2;

        if (r1 < 0 && r2 < 0) throw new System.Exception("Curve doesn't have roots in the interval ]0,1[!");

        List<float> infPts = new List<float>();
        if (r1 > 0) infPts.Add(r1);
        if (r2 > 0 && delta > MY_EPSILON) infPts.Add(r2); /// Excludes a repeated root
        return infPts.ToArray();
    }

    public abstract float[] GetInflectionPoints(int curveIndex);

    protected override void UpdateHandles(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 first = vertexList[curveIndex];
        Vector3 second = vertexList[curveIndex + 1];
        Vector3 prev = curveIndex > 0 ? vertexList[curveIndex - 1] : default;
        Vector3 next = curveIndex < (vertexList.Count - 2) ? vertexList[curveIndex + 2] : default;

        Vector3 lineSeg = second - first;
        Vector3 prevDir = curveIndex > 0 ? (first - prev) : lineSeg;
        Vector3 nextDir = curveIndex < (vertexList.Count - 2) ? (next - second) : lineSeg;

        float prevHandleDistance = (continuity == GeometricContinuity.G2 && curveIndex > 0) ?
            (first - prev).magnitude * smoothness * 0.5f :
            float.PositiveInfinity;
        float nextHandleDistance = (continuity == GeometricContinuity.G2 && curveIndex < (vertexList.Count - 2)) ?
            (next - second).magnitude * smoothness * 0.5f :
            float.PositiveInfinity;

        float handleDistance = lineSeg.magnitude * smoothness * 0.5f;
        handleList[curveIndex * 2] = first + (lineSeg + prevDir).normalized * Mathf.Min(prevHandleDistance, handleDistance);
        handleList[curveIndex * 2 + 1] = second - (lineSeg + nextDir).normalized * Mathf.Min(nextHandleDistance, handleDistance);

        //UpdateNormals(curveIndex);
    }

    public override void UpdateMeshes(float vertexSize)
    {
        base.UpdateMeshes(vertexSize);

        inflectionPoint.mesh = null;

        if (vertexList.Count > 1)
        {
            List<Vector3> inflectionPointsVertexList = new List<Vector3>(vertexList.Count - 1);
            for (int i = 0; i < (vertexList.Count - 1); i++)
            {
                try
                {
                    foreach (float infPt in GetInflectionPoints(i).Distinct())
                    {
                        inflectionPointsVertexList.Add(Evaluate(i, infPt));
                    }
                }
                catch (System.Exception) { }
            }

            if (inflectionPointsVertexList.Count > 0)
                inflectionPoint.mesh = RenderableObject.CreateVertexMesh(inflectionPointsVertexList, /*CanvasPlaneNormal,*/ vertexSize, 0.5f, PrimitiveType.Cube);
        }
    }

    public override void Render()
    {
        base.Render();
        if (!isActive) return;
        if (renderInflectionPoint && inflectionPoint.mesh != null) inflectionPoint.RenderNow(TRS);
    }

    /// <summary>
    /// Splits the curve at its inflection point. If the curve has two inflection points, their average is used.
    /// NOTE: for 3D curves, only the inflection points in the XZ plane are considered.
    /// </summary>
    /// <param name="curveIndex">Index of the curve to be split.</param>
    /// <returns>The number of splits.</returns>
    public abstract int SplitCurveAtInflectionPoint(int curveIndex);

    /// <summary>
    /// Splits the curve at the position defined by the parameter <paramref name="t"/>, with <paramref name="t"/> in the range [0, 1]. Creates one new anchor/vertex and two new handles.
    /// </summary>
    /// <param name="curveIndex">Index of the curve to be split.</param>
    /// <param name="t">Parameter where the curve will be split.</param>
    public override void SplitCurveAt(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);
        ValidateParameterValue(t);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];
        float u = (1 - t);
        Vector3 q0 = p0 * u + t * p1;
        Vector3 q1 = p2 * u + t * p3;
        Vector3 r0 = p0 * u * u + 2 * t * u * p1 + t * t * p2;
        Vector3 r1 = p1 * u * u + 2 * t * u * p2 + t * t * p3;
        Vector3 s = Evaluate(curveIndex, t);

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
public abstract class QuadraticBezierSpline : GenericBezierSpline
{
    #region CONSTRUCTORS
    protected QuadraticBezierSpline(float smoothness, GeometricContinuity continuity) : base(smoothness, 2, continuity) { }

    protected QuadraticBezierSpline(CubicBezierSpline cubicSpline) : this(cubicSpline.smoothness, cubicSpline.continuity)
    {
        ConvertCubicToQuadratic(cubicSpline);
    }
    #endregion

    protected abstract void ConvertCubicToQuadratic(CubicBezierSpline cubicSpline);

    /// <summary>
    /// Calculates and returns a new handle position that maintains the direction and orientation of both tangents. If that is not possible, an Exception is thrown.
    /// </summary>
    /// <param name="p0">First anchor.</param>
    /// <param name="p1">First handle.</param>
    /// <param name="p2">Second handle.</param>
    /// <param name="p3">Second anchor.</param>
    /// <returns>New handle.</returns>
    protected Vector2 DeriveHandleFromCubicCurve2D(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
    {
        Vector2 A = p1 - p0; /// First tangent
        Vector2 B = p3 - p2; /// Second tangent
        Vector2 C = p3 - p0; /// Line segment between anchors
        float AxB = MathUtils.Cross2D(A, B);
        float AxC = MathUtils.Cross2D(A, C);

        if (Mathf.Abs(AxB) < MY_EPSILON) /// Tangents are parallel
        {
            if (Mathf.Abs(AxC) > MY_EPSILON) /// And NOT coincident
                throw new System.Exception("Can't derive handle from cubic curve! Tagents are parallel and not coincident.");

            /// If AdC > 0, A points towards the last control point (p3). Basically, this tells us if the second tangent is "in front or behind" the first.
            float AdC = Vector2.Dot(A, C);
            /// If AdB > 0, A and B have the same orientation
            float AdB = Vector2.Dot(A, B);

            if (AdC < 0 && AdB > 0)
                /// In this case, the tangents have the same orientation, but, since p3 is behind the first tangent, we can't derive a new handle without reversing at least one of the tangents, what would break the curve continuity.
                throw new System.Exception("Can't derive handle from cubic curve! Some tagent would be reversed.");

            if (AdB > 0) return p0 + 0.5f * C; /// Same orientation; B in front of A.
            if (AdC > 0) return p2; /// Opposite orientation; B in front of A.
            if (AdC > 0) return p1; /// Opposite orientation; B behind A.

            throw new System.Exception("Something went wrong!");
        }
        else
        {
            float v = AxC / AxB;
            float u = (C.x - v * B.x) / A.x;

            const float Threshold = MY_EPSILON; /// Use values >= 0
            if (u < Threshold || v < Threshold)
                /// Accepting values near zero may result in null tangents. Increasing the Threshold value will prevent that, but the method may fail more often.
                throw new System.Exception("Can't derive handle from cubic curve! Tangents don't intersect.");

            return p0 + u * A; /// Intersection between A and B.
        }
    }

    public override Vector3 Evaluate(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);
        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex];
        Vector3 p2 = vertexList[curveIndex + 1];

        float u = (1f - t);
        return
            u * u * p0 + /// (1 - t)^2
            2 * t * u * p1 + /// 2t * (1 - t)
            t * t * p2;  /// t^2
    }

    protected override Vector3 GetTangent(int curveIndex, float t)
    {
        Vector3[] coefs = GetCoefficients(curveIndex);
        Vector3 tan = 2f * coefs[0] * t + coefs[1]; /// f'(t) = 2At + B /// tangent
        return tan.normalized;
    }

    protected override float GetCurvature(int curveIndex, float t)
    {
        Vector2[] coefs = GetCoefficients(curveIndex).Select(coef => coef.XZ()).ToArray(); /// XZ plane

        Vector2 dt = 2f * coefs[0] * t + coefs[1]; /// f'(t) = 2At + B
        Vector2 ddt = 2f * coefs[0]; /// f''(t) = 2A
        float m = dt.magnitude;
        return MathUtils.Cross2D(dt, ddt) / (m * m * m);
    }

    protected override Vector3[] GetCoefficients(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex];
        Vector3 p2 = vertexList[curveIndex + 1];

        Vector3 coefA = p0 - 2 * p1 + p2;
        Vector3 coefB = 2 * (p1 - p0);

        return new Vector3[] { coefA, coefB, p0 };
    }

    protected override void UpdateHandles(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 first = vertexList[curveIndex];
        Vector3 second = vertexList[curveIndex + 1];
        Vector3 next = curveIndex < (vertexList.Count - 2) ? vertexList[curveIndex + 2] : default;

        Vector3 lineSeg = (second - first);
        Vector3 prevDir = curveIndex > 0 ? (first - handleList[curveIndex - 1]) : lineSeg;
        Vector3 nextDir = curveIndex < (vertexList.Count - 2) ? (next - 2 * second + first) : lineSeg;

        float handleCollapsingFactor = Mathf.Max(0.25f, Mathf.Abs(Vector2.Dot(prevDir, nextDir)) / (prevDir.magnitude * nextDir.magnitude));
        float handleDistance = lineSeg.magnitude * smoothness * handleCollapsingFactor;
        handleList[curveIndex] = first + prevDir.normalized * handleDistance;

        //UpdateNormals(curveIndex);
    }

    public override void SplitCurveAt(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex];
        Vector3 p2 = vertexList[curveIndex + 1];
        float u = (1 - t);
        Vector3 q0 = p0 * u + t * p1;
        Vector3 q1 = p1 * u + t * p2;
        Vector3 s = Evaluate(curveIndex, t);

        int newCurveIndex = curveIndex + 1;
        /// Splitter vertex
        vertexList.Insert(newCurveIndex, s);
        /// First curve new handle
        handleList[curveIndex] = q0;
        /// Second curve new handle
        handleList.Insert(newCurveIndex, q1);
    }
}
