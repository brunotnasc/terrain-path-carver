using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public enum GeometricContinuity { G0, G1, G2 };

/// <summary>
/// 
/// </summary>
[System.Serializable]
public abstract class GenericBezierSpline : RenderableLine<Vector3>
{
    protected const float MY_EPSILON = 0.000001f;

    public readonly int Degree;

    public Color CurveColor { get => curve.Color; set => curve.Color = value; }
    public Color ControlPolygonColor { get => controlPolygon.Color; set => controlPolygon.Color = value; }
    public Color HandleColor { get => handles.Color; set => handles.Color = value; }
    public Color HandleLinesColor { get => handleLines.Color; set => handleLines.Color = value; }
    public Color MiddlePointsColor { get => middlePoints.Color; set => middlePoints.Color = value; }
    public bool RenderCurve { get; set; } = true;
    public bool RenderControlPolygon { get; set; } = true;
    public bool RenderHandles { get; set; } = true;
    public bool RenderHandleLines { get; set; } = true;
    public bool RenderMiddlePoints { get; set; } = true;
    public float Smoothness { get; set; }
    public GeometricContinuity Continuity { get; set; }

    public List<Vector3> handleList = new List<Vector3>();

    private readonly RenderableObject curve;
    private readonly RenderableObject controlPolygon;
    private readonly RenderableObject handles;
    private readonly RenderableObject handleLines;
    private readonly RenderableObject middlePoints;

    protected GenericBezierSpline(float smoothness, int degree, GeometricContinuity continuity) : this(Color.white, Color.white, smoothness, degree, continuity) { }

    protected GenericBezierSpline(Color curveColor, Color controlPointColor, float smoothness, int degree, GeometricContinuity continuity)
        : base(curveColor, controlPointColor)
    {
        if (degree != 2 && degree != 3) throw new System.ArgumentException("Degree must be 2 or 3!");

        Degree = degree;
        curve = new RenderableObject(LineColor, false);
        Color handleColor = VertexColor * 1f;// handleColor.a = 1f;
        controlPolygon = new RenderableObject(handleColor, false);
        handles = new RenderableObject(handleColor, true);
        handleLines = new RenderableObject(handleColor, false);
        middlePoints = new RenderableObject(handleColor, true);
        Smoothness = smoothness;
        Continuity = continuity;

        //if (typeof(T) == typeof(Vector2))
        //{
        //    CanvasPlaneNormal = -Vector3.forward;
        //}
    }

    public abstract Vector3 Evaluate(int curveIndex, float t);

    protected abstract Vector3[] GetCoefficients(int curveIndex);

    public abstract void SplitCurveAt(int curveIndex, float t);

    protected abstract void UpdateHandles(int curveIndex);

    /// <summary>
    /// Updates all handles.
    /// </summary>
    /// <param name="smoothness">Curve smoothness</param>
    public void UpdateHandles(float smoothness, GeometricContinuity g)
    {
        Smoothness = smoothness;
        Continuity = g;

        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            UpdateHandles(i);
        }
    }

    public override void PushVertex(Vector3 vertex)
    {
        vertexList.Add(vertex);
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
        Vector3 vertex = vertexList.Last();
        vertexList.RemoveAt(vertexList.Count - 1);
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

    public override void UpdateMeshes(float vertexSize)
    {
        const int CurveResolution = 50;

        vertices.Mesh = null;
        handles.Mesh = null;
        line.Mesh = null;
        curve.Mesh = null;
        controlPolygon.Mesh = null;
        handleLines.Mesh = null;
        middlePoints.Mesh = null;

        if (vertexList.Count == 0) return;

        vertices.Mesh = RenderableObject.CreateVertexMesh(vertexList, /*CanvasPlaneNormal,*/ vertexSize, 1f, PrimitiveType.Sphere);

        if (vertexList.Count > 1)
        {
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

            line.Mesh = RenderableObject.CreateLineMesh(vertexList);
            curve.Mesh = RenderableObject.CreateLineMesh(curveVertexList);
            controlPolygon.Mesh = RenderableObject.CreateLineMesh(ctrlPolyVertexList);
            handles.Mesh = RenderableObject.CreateVertexMesh(handleList, /*CanvasPlaneNormal,*/ vertexSize, 0.8f, PrimitiveType.Sphere);
            middlePoints.Mesh = RenderableObject.CreateVertexMesh(middlePointsVertexList, /*CanvasPlaneNormal,*/ vertexSize, 0.35f, PrimitiveType.Capsule);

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
                handleLines.Mesh = RenderableObject.CreateMesh(meshVertexList, meshIndices, MeshTopology.Lines);
            }
        }
    }

    public override void Render()
    {
        base.Render();
        if (RenderHandles && handles.Mesh != null) handles.RenderNow();
        if (RenderHandleLines && handleLines.Mesh != null) handleLines.RenderNow();
        if (RenderControlPolygon && controlPolygon.Mesh != null) controlPolygon.RenderNow();
        if (RenderCurve && curve.Mesh != null) curve.RenderNow();
        if (RenderMiddlePoints && middlePoints.Mesh != null) middlePoints.RenderNow();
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

    public static float Cross2D(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public abstract class CubicBezierSpline : GenericBezierSpline
{
    public Color InflectionPointsColor { get => inflectionPoints.Color; set => inflectionPoints.Color = value; }
    public bool RenderInflectionPoints { get; set; } = true;

    private readonly RenderableObject inflectionPoints;

    #region CONSTRUCTORS
    protected CubicBezierSpline(float smoothness, GeometricContinuity continuity) : this(Color.white, Color.white, smoothness, continuity) { }

    protected CubicBezierSpline(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity) : base(curveColor, controlPointColor, smoothness, 3, continuity)
    {
        inflectionPoints = new RenderableObject(VertexColor * 1f, true);
    }
    #endregion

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

    protected override Vector3[] GetCoefficients(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];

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
        float A = 6 * Cross2D(coefB, coefA); ///(coefA.y * coefB.x - coefA.x * coefB.y);
        float B = 6 * Cross2D(coefC, coefA); ///(coefA.y * coefC.x - coefA.x * coefC.y);
        float C = 2 * Cross2D(coefC, coefB); ///(coefB.y * coefC.x - coefB.x * coefC.y);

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

        float prevHandleDistance = (Continuity == GeometricContinuity.G2 && curveIndex > 0) ?
            (first - prev).magnitude * Smoothness * 0.5f :
            float.PositiveInfinity;
        float nextHandleDistance = (Continuity == GeometricContinuity.G2 && curveIndex < (vertexList.Count - 2)) ?
            (next - second).magnitude * Smoothness * 0.5f :
            float.PositiveInfinity;

        float handleDistance = lineSeg.magnitude * Smoothness * 0.5f;
        handleList[curveIndex * 2] = first + (lineSeg + prevDir).normalized * Mathf.Min(prevHandleDistance, handleDistance);
        handleList[curveIndex * 2 + 1] = second - (lineSeg + nextDir).normalized * Mathf.Min(nextHandleDistance, handleDistance);
    }

    public override void UpdateMeshes(float vertexSize)
    {
        base.UpdateMeshes(vertexSize);

        inflectionPoints.Mesh = null;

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
                inflectionPoints.Mesh = RenderableObject.CreateVertexMesh(inflectionPointsVertexList, /*CanvasPlaneNormal,*/ vertexSize, 0.5f, PrimitiveType.Cube);
        }
    }

    public override void Render()
    {
        base.Render();
        if (RenderInflectionPoints && inflectionPoints.Mesh != null) inflectionPoints.RenderNow();
    }

    /// <summary>
    /// Splits the curve at its inflection point. If the curve has two inflection points, their average is used.
    /// NOTE: for 3D curves, only the inflection points in the XZ plane are considered.
    /// </summary>
    /// <param name="curveIndex">Index of the curve to be split.</param>
    public abstract void SplitCurveAtInflectionPoint(int curveIndex);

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
[System.Serializable]
public abstract class QuadraticBezierSpline : GenericBezierSpline
{
    #region CONSTRUCTORS
    protected QuadraticBezierSpline(float smoothness, GeometricContinuity continuity) : base(smoothness, 2, continuity) { }

    protected QuadraticBezierSpline(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity) : base(curveColor, controlPointColor, smoothness, 2, continuity) { }

    protected QuadraticBezierSpline(CubicBezierSpline cubicSpline, Color curveColor, Color controlPointColor) : this(curveColor, controlPointColor, cubicSpline.Smoothness, cubicSpline.Continuity)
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
        float AxB = Cross2D(A, B);
        float AxC = Cross2D(A, C);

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
        float handleDistance = lineSeg.magnitude * Smoothness * handleCollapsingFactor;
        handleList[curveIndex] = first + prevDir.normalized * handleDistance;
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
