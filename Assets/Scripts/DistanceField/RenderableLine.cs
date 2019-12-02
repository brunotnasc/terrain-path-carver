using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 
/// </summary>
/// <typeparam name="T">Vector2 or Vector3</typeparam>
public abstract class RenderableLine<T> where T : struct
{
    public Vector3 CanvasPlaneNormal { get; set; } = Vector3.up;
    public Color VertexColor { get => vertices.Color; set => vertices.Color = value; }
    public Color LineColor { get => line.Color; set => line.Color = value; }
    public bool RenderLine { get; set; } = true;
    public bool RenderVertices { get; set; } = true;

    public List<T> vertexList = new List<T>();

    protected readonly RenderableObject line;
    protected readonly RenderableObject vertices;

    protected RenderableLine(Color lineColor, Color vertexColor)
    {
        line = new RenderableObject(lineColor, false);
        vertices = new RenderableObject(vertexColor, true);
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
public class RenderableObject
{
    public Color Color { get; set; }
    public Material Material { get; }
    public Mesh Mesh { get; set; }

    private static Mesh SphereMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere).GetComponent<MeshFilter>().sharedMesh;

    public RenderableObject(Color color, bool depthTest)
    {
        Color = color;
        Material = CreateMaterial(color, depthTest);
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
    public static Material CreateMaterial(Color color, bool depthTest)
    {
        Material mat = new Material(Shader.Find("Hidden/Internal-Colored"));
        //Material mat = new Material(Resources.Load<Material>("MarkerMaterial"));
        mat.color = color;
        mat.hideFlags = HideFlags.HideAndDontSave;
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        //mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        //mat.SetInt("_ZWrite", 0);
        mat.SetInt("_ZTest", //(int)UnityEngine.Rendering.CompareFunction.Disabled);
            depthTest ? (int)UnityEngine.Rendering.CompareFunction.LessEqual : (int)UnityEngine.Rendering.CompareFunction.Disabled);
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

    public static Mesh CreateLineMesh(List<Vector2> vertexList)
    {
        return CreateLineMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList());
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

    public static Mesh CreateCirclesMesh(List<Vector2> vertexList, Vector3 normal, float radius, int resolution, float scale = 1f)
    {
        return CreateCirclesMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), normal, radius, resolution, scale);
    }

    public static Mesh CreateCirclesMesh(List<Vector3> vertexList, Vector3 normal, float radius, int resolution, float scale = 1f)
    {
        if (vertexList == null) throw new System.ArgumentNullException("Vertex List cannot be null!");
        if (vertexList.Count == 0) throw new System.ArgumentException("Vertex List is empty!");
        if (normal.sqrMagnitude == 0f) throw new System.ArgumentException("Normal vector cannot be the null vector!");
        if (radius <= 0f) throw new System.ArgumentException("Radius must be greater than zero!");
        if (resolution < 3) throw new System.ArgumentException("Resolution must be greater than two!");
        if (scale <= 0f) throw new System.ArgumentException("Scale must be greater than zero!");

        resolution = Mathf.Max(3, Mathf.CeilToInt(resolution * scale));

        Vector3[] ver = SphereMesh.vertices;
        Vector3[] nor = SphereMesh.normals;
        int[] ind = SphereMesh.GetIndices(0);

        List<Vector3> meshVertices = new List<Vector3>();
        List<Vector3> meshNormals = new List<Vector3>();
        List<int> meshIndices = new List<int>();
        for (int i = 0; i < vertexList.Count; i++)
        {
            meshVertices.AddRange(ver.Select(v => (v * radius) + vertexList[i]));
            meshNormals.AddRange(nor);
            meshIndices.AddRange(ind.Select(index => index + ver.Length * i));
        }


        Mesh mesh = new Mesh();
        mesh.indexFormat = meshVertices.Count < (2 >> 16) ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(meshVertices);
        mesh.SetNormals(meshNormals);
        mesh.SetIndices(meshIndices.ToArray(), MeshTopology.Triangles, 0);
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        return mesh;

        //Vector3 y_ = normal.normalized;
        //Vector3 z_ = Vector3.Cross(normal, (normal - Vector3.right).sqrMagnitude < 0.1f ? Vector3.up : Vector3.right).normalized;
        //Vector3 x_ = Vector3.Cross(z_, y_).normalized;
        //Matrix4x4 m = new Matrix4x4(x_, y_, z_, new Vector4(0, 0, 0, 1));
        //Matrix4x4 m_inv = m.inverse;

        //Vector3[] meshVertices = new Vector3[vertexList.Count * (resolution + 1)];
        //int[] meshIndices = new int[vertexList.Count * resolution * 3];

        //for (int i = 0; i < vertexList.Count; i++)
        //{
        //    Vector3 centerVertex = vertexList[i];
        //    int centerVertexIndex = i * (resolution + 1);
        //    meshVertices[centerVertexIndex] = centerVertex;

        //    for (int j = 0; j < resolution; j++)
        //    {
        //        float angle = (float)j / resolution * Mathf.PI * 2f;
        //        float x = Mathf.Sin(angle) * radius * scale;
        //        float z = Mathf.Cos(angle) * radius * scale;

        //        Vector3 vertex = centerVertex + m_inv.MultiplyPoint3x4(new Vector3(x, 0f, z));

        //        int vertexIndex = centerVertexIndex + j + 1;
        //        meshVertices[vertexIndex] = vertex;

        //        int triIndex = (i * resolution + j) * 3;
        //        meshIndices[triIndex] = centerVertexIndex;
        //        meshIndices[triIndex + 1] = vertexIndex;
        //        meshIndices[triIndex + 2] = j < (resolution - 1) ? (vertexIndex + 1) : (centerVertexIndex + 1);
        //    }
        //}

        //return CreateMesh(meshVertices.ToList(), meshIndices, MeshTopology.Triangles);
    }
}

public enum GeometricContinuity { G1, G2 };