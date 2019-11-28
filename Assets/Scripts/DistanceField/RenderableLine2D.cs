using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 
/// </summary>
public class RenderableObject
{
    public Color Color { get; set; }
    public Material Material { get; }
    public Mesh Mesh { get; set; }

    public RenderableObject(Color color)
    {
        Color = color;
        Material = CreateMaterial(color);//, false);
    }

    public void RenderNow()
    {
        if (Mesh != null)
        {
            Material.SetPass(0);
            Material.color = Color;
            Graphics.DrawMeshNow(Mesh, Matrix4x4.identity);
        }
    }
    public static Material CreateMaterial(Color color)//, bool lineDepthTest)
    {
        Material mat = new Material(Shader.Find("Hidden/Internal-Colored"));
        mat.color = color;
        mat.hideFlags = HideFlags.HideAndDontSave;
        //mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        //mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        //mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        //mat.SetInt("_ZWrite", 0);
        mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Disabled);
        //lineDepthTest ? (int)UnityEngine.Rendering.CompareFunction.LessEqual : (int)UnityEngine.Rendering.CompareFunction.Disabled);
        return mat;
    }

    public static Mesh CreateMesh(List<Vector3> vertices, int[] indices, MeshTopology topology, int submeshIndex = 0)
    {
        Mesh mesh = new Mesh();
        mesh.indexFormat = vertices.Count < (2 >> 16) ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, topology, submeshIndex);
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        return mesh;
    }

    public static Mesh CreateLineMesh(List<Vector3> vertexList)
    {
        if (vertexList == null) { Debug.LogError("Vertex List cannot be null!"); return null; } /// throw new System.ArgumentNullException("Vertex List cannot be null!");
        if (vertexList.Count == 0) { Debug.LogError("Vertex List is empty!"); return null; } /// throw new System.ArgumentException("Vertex List is empty!");

        int[] meshIndices = new int[(vertexList.Count - 1) * 2];

        for (int i = 0; i < vertexList.Count; i++)
        {
            if (i < (vertexList.Count - 1))
            {
                meshIndices[i * 2] = i;
                meshIndices[i * 2 + 1] = i + 1;
            }
        }

        return CreateMesh(vertexList, meshIndices, MeshTopology.Lines);
    }

    public static Mesh CreateCirclesMesh(List<Vector3> vertexList, Vector3 normal, float radius, int resolution)
    {
        if (vertexList == null) { Debug.LogError("Vertex List cannot be null!"); return null; } /// throw new System.ArgumentNullException("Vertex List cannot be null!");
        if (vertexList.Count == 0) { Debug.LogError("Vertex List is empty!"); return null; } /// throw new System.ArgumentException("Vertex List is empty!");
        if (normal.sqrMagnitude == 0f) { Debug.LogError("Normal vector cannot be the null vector!"); return null; } /// throw new System.ArgumentException("Normal vector cannot be the null vector!");
        if (radius <= 0f) { Debug.LogError("Radius must be greater than zero!"); return null; } /// throw new System.ArgumentException("Radius must be greater than zero!");
        if (resolution < 3) { Debug.LogError("Resolution must be greater than two!"); return null; } /// throw new System.ArgumentException("Resolution must be greater than two!");

        Vector3 y_ = normal.normalized;
        Vector3 z_ = Vector3.Cross(normal, (normal - Vector3.right).sqrMagnitude < 0.1f ? Vector3.up : Vector3.right).normalized;
        Vector3 x_ = Vector3.Cross(z_, y_).normalized;
        Matrix4x4 m = new Matrix4x4(x_, y_, z_, new Vector4(0, 0, 0, 1));
        Matrix4x4 m_inv = m.inverse;

        Vector3[] meshVertices = new Vector3[vertexList.Count * (resolution + 1)];
        int[] meshIndices = new int[vertexList.Count * resolution * 3];

        for (int i = 0; i < vertexList.Count; i++)
        {
            Vector3 centerVertex = vertexList[i];
            int centerVertexIndex = i * (resolution + 1);
            meshVertices[centerVertexIndex] = centerVertex;

            for (int j = 0; j < resolution; j++)
            {
                float angle = (float)j / resolution * Mathf.PI * 2f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius;

                Vector3 vertex = centerVertex + m_inv.MultiplyPoint3x4(new Vector3(x, 0f, z));

                int vertexIndex = centerVertexIndex + j + 1;
                meshVertices[vertexIndex] = vertex;

                int triIndex = (i * resolution + j) * 3;
                meshIndices[triIndex] = centerVertexIndex;
                meshIndices[triIndex + 1] = vertexIndex;
                meshIndices[triIndex + 2] = j < (resolution - 1) ? (vertexIndex + 1) : (centerVertexIndex + 1);
            }
        }

        return CreateMesh(meshVertices.ToList(), meshIndices, MeshTopology.Triangles);
    }
}

/// <summary>
/// 
/// </summary>
/// <typeparam name="T"></typeparam>
public abstract class RenderableLine<T> where T : struct
{
    public Color VertexColor { get => vertices.Color; set => vertices.Color = value; }
    public Color LineColor { get => line.Color; set => line.Color = value; }

    public bool RenderLine { get; set; } = true;
    public bool RenderVertices { get; set; } = true;

    public List<T> vertexList = new List<T>();

    protected readonly RenderableObject line;
    protected readonly RenderableObject vertices;

    protected RenderableLine(Color lineColor, Color vertexColor)
    {
        line = new RenderableObject(lineColor);
        vertices = new RenderableObject(vertexColor);
    }

    public virtual void Render()
    {
        if (RenderVertices) vertices.RenderNow();
        if (RenderLine) line.RenderNow();
    }

    public abstract void PushVertex(T vertex);

    public abstract void InsertVertex(int index, T vertex);

    public abstract T PopVertex();

    public abstract T RemoveVertex(int index);

    public abstract void UpdateMeshes(float radius, int resolution);

    public abstract void Clear();
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class Polyline2D : RenderableLine<Vector2>
{
    public Polyline2D(Color lineColor, Color vertexColor) : base(lineColor, vertexColor) { }

    public override void PushVertex(Vector2 vertex)
    {
        vertexList.Add(vertex);
    }

    public override void InsertVertex(int index, Vector2 vertex)
    {
        vertexList.Insert(index, vertex);
    }

    public override Vector2 PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override Vector2 RemoveVertex(int index)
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
        line.Mesh = RenderableObject.CreateLineMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList());
        vertices.Mesh = RenderableObject.CreateCirclesMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), -Vector3.forward, radius, resolution);
    }

}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public abstract class GenericBezierSpline2D : RenderableLine<Vector2>
{
    public enum GeometricContinuity { G1, G2 };

    public readonly int Degree;

    public Color HandleColor { get => handles.Color; set => handles.Color = value; }
    public bool RenderCurve { get; set; } = true;
    public bool RenderControlPolygon { get; set; } = true;
    public bool RenderHandles { get; set; } = true;
    public bool RenderHandleLines { get; set; } = true;
    public bool RenderInflectionPoints { get; set; } = true;
    public float Smoothness { get; set; }
    public GeometricContinuity Continuity { get; set; }

    public List<Vector2> handleList = new List<Vector2>();

    private readonly RenderableObject curve;
    private readonly RenderableObject controlPolygon;
    private readonly RenderableObject handles;
    private readonly RenderableObject handleLines;
    private readonly RenderableObject inflectionPoints;

    protected GenericBezierSpline2D(Color curveColor, Color controlPointColor, float smoothness, int degree, GeometricContinuity continuity)
        : base(curveColor, controlPointColor)
    {
        if (degree != 2 && degree != 3) throw new System.ArgumentException("Degree must be 2 or 3!");

        Degree = degree;
        curve = new RenderableObject(LineColor);
        Color handleColor = VertexColor * 0.5f;
        controlPolygon = new RenderableObject(handleColor);
        handles = new RenderableObject(handleColor);
        handleLines = new RenderableObject(handleColor);
        inflectionPoints = new RenderableObject(handleColor);
        Smoothness = smoothness;
        Continuity = continuity;
    }

    public abstract Vector2 Evaluate(int curveIndex, float t);

    protected abstract float GetInflectionPointParameter(int curveIndex);

    protected abstract void UpdateHandles(int curveIndex);

    /// <summary>
    /// Recreates all handles.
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

    public override void PushVertex(Vector2 vertex)
    {
        vertexList.Add(vertex);
        if (vertexList.Count > 1)
        {
            /// Add placeholder handles, for list allocation purposes.
            for (int i = 0; i < (Degree - 1); i++, handleList.Add(Vector2.zero)) ;
            /// Update the previous Bézier curve (if it exists) and newly create one.
            if (vertexList.Count > 2) UpdateHandles(vertexList.Count - 3); /// Previous
            UpdateHandles(vertexList.Count - 2); /// Current
        }
    }

    public override void InsertVertex(int index, Vector2 vertex)
    {
        vertexList.Insert(index, vertex);
        if (vertexList.Count > 1)
        {
            /// Add placeholder handles, for list allocation purposes.
            for (int i = 0; i < (Degree - 1); i++, handleList.Insert(index * (Degree - 1), Vector2.zero)) ;
            /// Update the previous Bézier curve (if it exists), the newly create one, and the next (if it exists).
            if (index > 1) UpdateHandles(index - 2); /// Previous
            UpdateHandles(index - 1); /// Current
            if (index < (vertexList.Count - 1)) UpdateHandles(index); /// Next
        }
    }

    public override Vector2 PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override Vector2 RemoveVertex(int index)
    {
        if (vertexList.Count == 0) throw new System.InvalidOperationException("Vertex List is empty!");
        Vector2 vertex = vertexList.Last();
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

        if (vertexList.Count == 0) return;

        if (vertexList.Count > 1)
        {
            List<Vector3> curveVertexList = new List<Vector3>((vertexList.Count - 1) * Degree + 1);
            List<Vector3> ctrlPolyVertexList = new List<Vector3>(vertexList.Count + handleList.Count);
            List<Vector3> inflectionPointsVertexList = new List<Vector3>(vertexList.Count - 1);
            for (int i = 0; i < (vertexList.Count - 1); i++)
            {
                //inflectionPointsVertexList.Add(Evaluate(i, 0.5f));
                inflectionPointsVertexList.Add(Evaluate(i, GetInflectionPointParameter(i)));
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

            line.Mesh = RenderableObject.CreateLineMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList());
            curve.Mesh = RenderableObject.CreateLineMesh(curveVertexList);
            controlPolygon.Mesh = RenderableObject.CreateLineMesh(ctrlPolyVertexList);
            handles.Mesh = RenderableObject.CreateCirclesMesh(handleList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), -Vector3.forward, radius * 0.5f, Mathf.Max(3, Mathf.CeilToInt(0.5f * resolution)));
            inflectionPoints.Mesh = RenderableObject.CreateCirclesMesh(inflectionPointsVertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), -Vector3.forward, radius * 0.75f, Mathf.Max(3, Mathf.CeilToInt(0.75f * resolution)));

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

        vertices.Mesh = RenderableObject.CreateCirclesMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), -Vector3.forward, radius, resolution);
    }

    public override void Render()
    {
        base.Render();
        if (RenderHandles) handles.RenderNow();
        if (RenderHandleLines) handleLines.RenderNow();
        if (RenderControlPolygon) controlPolygon.RenderNow();
        if (RenderCurve) curve.RenderNow();
        if (RenderInflectionPoints) inflectionPoints.RenderNow();
    }
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class CubicBezierSpline2D : GenericBezierSpline2D
{
    public CubicBezierSpline2D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
    : base(curveColor, controlPointColor, smoothness, 3, continuity) { }

    public override Vector2 Evaluate(int curveIndex, float t)
    {
        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex * 2];
        Vector2 p2 = handleList[curveIndex * 2 + 1];
        Vector2 p3 = vertexList[curveIndex + 1];

        float c = (1f - t);
        return
            c * c * c * p0 + /// (1 - t)^3
            3 * t * c * c * p1 + /// 3t * (1 - t)^2
            3 * t * t * c * p2 + /// 3t^2 * (1 - t)
            t * t * t * p3;  /// t^3
    }

    protected override float GetInflectionPointParameter(int curveIndex)
    {
        //return 0.5f;

        Vector2 p0 = vertexList[curveIndex];
        Vector2 p1 = handleList[curveIndex * 2];
        Vector2 p2 = handleList[curveIndex * 2 + 1];
        Vector2 p3 = vertexList[curveIndex + 1];

        Vector2 a = -1 * (-p0 + 3 * p1 - 3 * p2 + p3);
        Vector2 b = 6 * (3 * p0 - 6 * p1 - 3 * p2);

        
    }

    protected override void UpdateHandles(int curveIndex)
    {
        if (curveIndex < 0 || curveIndex >= (vertexList.Count - 1))
            throw new System.ArgumentException(string.Format("Curve Index ({0}) out of the reange [{1}, {2}]!", curveIndex, 0, (vertexList.Count - 1)));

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
}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class QuadraticBezierSpline2D : GenericBezierSpline2D
{
    public QuadraticBezierSpline2D(Color curveColor, Color controlPointColor, float smoothness, GeometricContinuity continuity)
        : base(curveColor, controlPointColor, smoothness, 2, continuity) { }

    public override Vector2 Evaluate(int curveIndex, float t)
    {
        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex];
        Vector3 p2 = vertexList[curveIndex + 1];

        float c = (1f - t);
        return
            c * c * p0 + /// (1 - t)^2
            2 * t * c * p1 + /// 2t * (1 - t)
            t * t * p2;  /// t^2
    }

    protected override float GetInflectionPointParameter(int curveIndex)
    {
        return 0.5f;
    }

    protected override void UpdateHandles(int curveIndex)
    {
        if (curveIndex < 0 || curveIndex >= (vertexList.Count - 1))
            throw new System.ArgumentException(string.Format("Curve Index ({0}) out of the reange [{1}, {2}]!", curveIndex, 0, (vertexList.Count - 1)));

        Vector2 lineSeg = (vertexList[curveIndex + 1] - vertexList[curveIndex]);
        Vector2 prevDir = curveIndex > 0 ? (vertexList[curveIndex] - handleList[curveIndex - 1]) : lineSeg;
        Vector2 nextDir = curveIndex < (vertexList.Count - 2) ? (vertexList[curveIndex + 2] - 2 * vertexList[curveIndex + 1] + vertexList[curveIndex]) : lineSeg;

        float handleCollapsingFactor = Mathf.Max(0.25f, Mathf.Abs(Vector2.Dot(prevDir, nextDir)) / (prevDir.magnitude * nextDir.magnitude));
        float handleDistance = lineSeg.magnitude * Smoothness * handleCollapsingFactor;
        handleList[curveIndex] = vertexList[curveIndex] + (prevDir).normalized * handleDistance;
    }
}