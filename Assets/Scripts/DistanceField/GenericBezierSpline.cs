using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 
/// </summary>
[System.Serializable]
public abstract class GenericBezierSpline<T> : RenderableLine<T> where T : IVector
{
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

    public List<T> handleList = new List<T>();

    private readonly RenderableObject curve;
    private readonly RenderableObject controlPolygon;
    private readonly RenderableObject handles;
    private readonly RenderableObject handleLines;
    private readonly RenderableObject middlePoints;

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

        if (typeof(T) == typeof(Vector2D))
        {
            CanvasPlaneNormal = -Vector3.forward;
        }
    }

    public abstract T Evaluate(int curveIndex, float t);

    public abstract void SplitCurve(int curveIndex, float t);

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

    public override void PushVertex(T vertex)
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

    public override void InsertVertex(int index, T vertex)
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

    public override T PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override T RemoveVertex(int index)
    {
        if (vertexList.Count == 0) throw new System.InvalidOperationException("Vertex List is empty!");
        T vertex = vertexList.Last();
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

    public override void UpdateMeshes(float radius, int resolution)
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

        vertices.Mesh = RenderableObject.CreateVertexMesh(vertexList, CanvasPlaneNormal, radius, resolution, 1f, PrimitiveType.Sphere);

        if (vertexList.Count > 1)
        {
            List<Vector3> curveVertexList = new List<Vector3>((vertexList.Count - 1) * Degree + 1);
            List<Vector3> ctrlPolyVertexList = new List<Vector3>(vertexList.Count + handleList.Count);
            List<Vector3> middlePointsVertexList = new List<Vector3>(vertexList.Count - 1);

            for (int i = 0; i < (vertexList.Count - 1); i++)
            {
                middlePointsVertexList.Add(Evaluate(i, 0.5f).Vector3);
                ctrlPolyVertexList.Add(vertexList[i].Vector3);
                ctrlPolyVertexList.Add(handleList[i * (Degree - 1)].Vector3);
                if (Degree == 3) ctrlPolyVertexList.Add(handleList[i * 2 + 1].Vector3);

                for (int j = 0; j < CurveResolution; j++)
                {
                    float ta = (float)j / CurveResolution;
                    float tb = (float)(j + 1) / CurveResolution;

                    Vector3 a = Evaluate(i, ta).Vector3;
                    Vector3 b = Evaluate(i, tb).Vector3;

                    curveVertexList.Add(a);
                    if (i < (vertexList.Count - 1)) curveVertexList.Add(b);
                }
            }
            ctrlPolyVertexList.Add(vertexList.Last().Vector3);

            line.Mesh = RenderableObject.CreateLineMesh(vertexList);
            curve.Mesh = RenderableObject.CreateLineMesh(curveVertexList);
            controlPolygon.Mesh = RenderableObject.CreateLineMesh(ctrlPolyVertexList);
            handles.Mesh = RenderableObject.CreateVertexMesh(handleList, CanvasPlaneNormal, radius, resolution, 0.8f, PrimitiveType.Sphere);
            middlePoints.Mesh = RenderableObject.CreateVertexMesh(middlePointsVertexList, CanvasPlaneNormal, radius, resolution, 0.35f, PrimitiveType.Capsule);

            /// Create handle lines mesh
            {
                List<Vector3> meshVertexList = new List<Vector3>((vertexList.Count - 1) * Degree + 1);
                int[] meshIndices = new int[(vertexList.Count - 1) * 4];
                for (int i = 0; i < (vertexList.Count - 1); i++)
                {
                    meshVertexList.Add(vertexList[i].Vector3);
                    meshVertexList.Add(handleList[i * (Degree - 1)].Vector3);
                    if (Degree == 3) meshVertexList.Add(handleList[i * 2 + 1].Vector3);

                    int j = i * 4;
                    int k = i * Degree;
                    meshIndices[j] = k;
                    meshIndices[j + 1] = k + 1;
                    meshIndices[j + 2] = k + Degree - 1;
                    meshIndices[j + 3] = k + Degree;
                }
                meshVertexList.Add(vertexList.Last().Vector3);
                handleLines.Mesh = RenderableObject.CreateMesh(meshVertexList, meshIndices, MeshTopology.Lines);
            }
        }
    }

    public override void Render()
    {
        base.Render();
        if (RenderHandles) handles.RenderNow();
        if (RenderHandleLines) handleLines.RenderNow();
        if (RenderControlPolygon) controlPolygon.RenderNow();
        if (RenderCurve) curve.RenderNow();
        if (RenderMiddlePoints) middlePoints.RenderNow();
    }

    protected void ValidateCurveIndex(int curveIndex)
    {
        if (curveIndex < 0 || curveIndex >= (vertexList.Count - 1))
            throw new System.ArgumentException(string.Format("Curve Index ({0}) out of the range [{1}, {2}]!", curveIndex, 0, (vertexList.Count - 1)));
    }

    public static float Cross2D(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}