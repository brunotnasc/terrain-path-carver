using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public class RenderableObject
{
    public Color Color { get; set; }

    private Material material;
    private Mesh mesh;

    public RenderableObject(Color color)
    {
        Color = color;
        material = CreateMaterial(color, false);
    }

    public void SetMesh(List<Vector3> vertices, int[] indices, MeshTopology topology, int submeshIndex = 0)
    {
        mesh = new Mesh();
        mesh.indexFormat = vertices.Count < (2 >> 16) ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, topology, submeshIndex);
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
    }

    public void RenderNow()
    {
        if (mesh != null)
        {
            material.SetPass(0);
            material.color = Color;
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
        }
    }
    public static Material CreateMaterial(Color color, bool lineDepthTest)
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
}

public abstract class RenderableLine<T> where T : struct
{
    public Color VertexColor { get => vertices.Color; }
    public Color LineColor { get => line.Color; }

    public bool RenderLine { get; set; }
    public bool RenderVertices { get; set; }

    public List<T> vertexList = new List<T>();

    protected RenderableObject line;
    protected RenderableObject vertices;

    protected RenderableLine(Color lineColor, Color vertexColor)
    {
        RenderLine = true;
        RenderVertices = true;

        line = new RenderableObject(lineColor);
        vertices = new RenderableObject(vertexColor);
    }

    public virtual void Render()
    {
        if (RenderVertices) vertices.RenderNow();
        if (RenderLine) line.RenderNow();
    }

    public abstract void AddVertex(T vertex);

    public abstract void UpdateMeshes(int vertexMeshResolution);

    public abstract void Clear();
}

public class Polyline2D : RenderableLine<Vector2>
{
    public Polyline2D(Color lineColor, Color vertexColor) : base(lineColor, vertexColor) { }

    public override void AddVertex(Vector2 vertex)
    {
        vertexList.Add(vertex);
    }

    public override void Clear()
    {
        vertexList.Clear();
    }

    public override void UpdateMeshes(int vertexMeshResolution)
    {
        vertexMeshResolution = Mathf.Max(vertexMeshResolution, 3);

        Vector3[] lineV = new Vector3[vertexList.Count];
        int[] lineI = new int[(vertexList.Count - 1) * 2];

        Vector3[] vertexV = new Vector3[vertexList.Count * (vertexMeshResolution + 1)];
        int[] vertexI = new int[vertexList.Count * vertexMeshResolution * 3];

        for (int i = 0; i < vertexList.Count; i++)
        {
            lineV[i] = vertexList[i];

            if (i < (vertexList.Count - 1))
            {
                lineI[i * 2] = i;
                lineI[i * 2 + 1] = i + 1;
            }

            int centerVertexIndex = i * (vertexMeshResolution + 1);
            vertexV[centerVertexIndex] = vertexList[i];

            for (int j = 0; j < vertexMeshResolution; j++)
            {
                int vertexIndex = centerVertexIndex + j + 1;
                vertexV[vertexIndex] = vertexList[i + j + 1];

                int triIndex = (i * vertexMeshResolution + j) * 3;
                vertexI[triIndex] = centerVertexIndex;
                vertexI[triIndex + 1] = vertexIndex;
                vertexI[triIndex + 2] = j < (vertexMeshResolution - 1) ? (vertexIndex + 1) : (centerVertexIndex + 1);
            }
        }

        line.SetMesh(lineV.ToList(), lineI, MeshTopology.Lines);
        vertices.SetMesh(vertexV.ToList(), vertexI, MeshTopology.Triangles);
    }
}

[System.Serializable]
public class CubicBezierSpline2D : RenderableLine<Vector2>
{
    public Color HandleColor { get; set; }

    private RenderableObject handles;

    public List<Vector2> handleList = new List<Vector2>();

    public CubicBezierSpline2D(Polyline2D polyline, float smoothness) : base(polyline.LineColor, polyline.VertexColor)
    {
        vertexList = polyline.vertexList;
        HandleColor = polyline.VertexColor;
        handles = new RenderableObject(HandleColor);
        UpdateHandles(smoothness);
        UpdateMeshes(10);
    }

    public Vector2 Evaluate(int curveIndex, float t)
    {
        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];

        float c = (1f - t);
        return
            c * c * c * p0 + /// (1 - t)^3
            3 * t * c * c * p1 + /// 3t * (1 - t)^2
            3 * t * t * c * p2 + /// 3t^2 * (1 - t)
            t * t * t * p3;  /// t^3
    }

    public void UpdateHandles(float smoothness)
    {
        handleList.Clear();

        for (int i = 0; i < (vertexList.Count - 1); i++)
        {
            Vector2 lineSeg = (vertexList[i + 1] - vertexList[i]);
            Vector2 prevDir = i > 0 ? (vertexList[i] - vertexList[i - 1]) : lineSeg;
            Vector2 nextDir = i < (vertexList.Count - 2) ? (vertexList[i + 2] - vertexList[i + 1]) : lineSeg;

            float handleDistance = lineSeg.magnitude * smoothness * 0.5f;
            handleList.Add(vertexList[i] + (lineSeg + prevDir).normalized * handleDistance);
            handleList.Add(vertexList[i + 1] - (lineSeg + nextDir).normalized * handleDistance);
        }
    }

    public override void AddVertex(Vector2 vertex)
    {
        throw new System.NotImplementedException();
    }

    public override void Clear()
    {
        vertexList.Clear();
        handleList.Clear();
    }

    public override void UpdateMeshes(int vertexMeshResolution)
    {
        vertexMeshResolution = Mathf.Max(vertexMeshResolution, 3);

        Vector3[] lineV = new Vector3[vertexList.Count];
        int[] lineI = new int[(vertexList.Count - 1) * 2];

        Vector3[] vertexV = new Vector3[vertexList.Count * (vertexMeshResolution + 1)];
        int[] vertexI = new int[vertexList.Count * vertexMeshResolution * 3];

        for (int i = 0; i < vertexList.Count; i++)
        {
            lineV[i] = vertexList[i];

            if (i < (vertexList.Count - 1))
            {
                lineI[i * 2] = i;
                lineI[i * 2 + 1] = i + 1;
            }

            int centerVertexIndex = i * (vertexMeshResolution + 1);
            vertexV[centerVertexIndex] = vertexList[i];

            for (int j = 0; j < vertexMeshResolution; j++)
            {
                int vertexIndex = centerVertexIndex + j + 1;
                vertexV[vertexIndex] = vertexList[i + j + 1];

                int triIndex = (i * vertexMeshResolution + j) * 3;
                vertexI[triIndex] = centerVertexIndex;
                vertexI[triIndex + 1] = vertexIndex;
                vertexI[triIndex + 2] = j < (vertexMeshResolution - 1) ? (vertexIndex + 1) : (centerVertexIndex + 1);
            }
        }

        line.SetMesh(lineV.ToList(), lineI, MeshTopology.Lines);
        vertices.SetMesh(vertexV.ToList(), vertexI, MeshTopology.Triangles);
        handles.SetMesh(vertexV.ToList(), vertexI, MeshTopology.Triangles);
    }
}