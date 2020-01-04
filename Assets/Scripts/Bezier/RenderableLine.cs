using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 
/// </summary>
/// <typeparam name="T">Vector2, Vector3, Vector4</typeparam>
public abstract class RenderableLine<T> where T : struct
{
    public Color VertexColor { get => vertex.color; set => vertex.color = value; }
    public Color LineColor { get => line.color; set => line.color = value; }

    public List<T> vertexList = new List<T>();
    public bool isActive = true;
    public bool renderVertex = true;
    public bool renderLine;
    //public Vector3 canvasPlaneNormal = Vector3.up;

    public Vector3 position = Vector3.zero;
    public Vector3 scale = Vector3.one;
    public Quaternion rotation = Quaternion.identity;
    public Matrix4x4 TRS { get => Matrix4x4.TRS(position, rotation, scale); }

    public readonly RenderableObject line;
    public readonly RenderableObject vertex;

    protected RenderableLine()
    {
        line = new RenderableObject(Color.white, true);
        vertex = new RenderableObject(Color.white, true);
    }

    public virtual void Render()
    {
        if (!isActive) return;

        if (renderLine && line.mesh != null) line.RenderNow(TRS);
        if (renderVertex && vertex.mesh != null) vertex.RenderNow(TRS);
    }

    public abstract void PushVertex(T vertex);

    public abstract void InsertVertex(int index, T vertex);

    public abstract T PopVertex();

    public abstract T RemoveVertex(int index);

    public abstract void UpdateMeshes(float vertexSize);

    public abstract void Clear();
}


/// <summary>
/// 
/// </summary>
public class RenderableObject
{
    public struct RenderingConfig
    {
        public Color color;
        public bool depthTest;
        public bool render;

        public RenderingConfig(Color color, bool depthTest, bool render)
        {
            this.color = color;
            this.depthTest = depthTest;
            this.render = render;
        }
    }

    public Color color;
    public Material material;
    public Mesh mesh;
    public bool depthTest;

    private static readonly Mesh SphereMesh;
    private static readonly Mesh CapsuleMesh;
    private static readonly Mesh CubeMesh;

    static RenderableObject()
    {
        GameObject sphereGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        GameObject capsuleGO = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        GameObject cubeGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
        SphereMesh = sphereGO.GetComponent<MeshFilter>().sharedMesh;
        CapsuleMesh = capsuleGO.GetComponent<MeshFilter>().sharedMesh;
        CubeMesh = cubeGO.GetComponent<MeshFilter>().sharedMesh;
        GameObject.Destroy(sphereGO);
        GameObject.Destroy(capsuleGO);
        GameObject.Destroy(cubeGO);
    }

    public RenderableObject(Color color, bool depthTest)
    {
        this.color = color;
        this.depthTest = depthTest;
        material = CreateMaterial(color, depthTest);
    }

    public void RenderNow(Matrix4x4 matrix)
    {
        if (mesh == null) throw new System.Exception("RenderableObject has no mesh!");

        material.SetPass(0);
        material.color = color;
        SetDepthTest(material, depthTest);
        Graphics.DrawMeshNow(mesh, matrix);
    }

    public void RenderNow() { RenderNow(Matrix4x4.identity); }

    public static Material CreateMaterial(Color color, bool depthTest)
    {
        Material mat = new Material(Shader.Find("Hidden/Internal-Colored"));
        //Material mat = new Material(Resources.Load<Material>("MarkerMaterial"));
        mat.color = color;
        mat.hideFlags = HideFlags.HideAndDontSave;
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        SetDepthTest(mat, depthTest);
        return mat;
    }

    private static void SetDepthTest(Material mat, bool depthTest)
    {
        //mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        //mat.SetInt("_ZWrite", 0);
        mat.SetInt("_ZTest", //(int)UnityEngine.Rendering.CompareFunction.Disabled);
            depthTest ? (int)UnityEngine.Rendering.CompareFunction.LessEqual : (int)UnityEngine.Rendering.CompareFunction.Disabled);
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

    public static Mesh CreateLineMesh(List<Vector4> vertexList)
    {
        return CreateLineMesh(vertexList.Select(v => new Vector3(v.x, v.y, v.z)).ToList());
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

    public static Mesh CreateVertexMesh(List<Vector2> vertexList, /*Vector3 normal,*/ float vertexSize, float scale = 1f, PrimitiveType meshPrimitiveType = PrimitiveType.Cube)
    {
        return CreateVertexMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), /*normal,*/ vertexSize, scale, meshPrimitiveType);
    }

    public static Mesh CreateVertexMesh(List<Vector4> vertexList, /*Vector3 normal,*/ float vertexSize, float scale = 1f, PrimitiveType meshPrimitiveType = PrimitiveType.Cube)
    {
        return CreateVertexMesh(vertexList.Select(v => new Vector3(v.x, v.y, v.z)).ToList(), /*normal,*/ vertexSize, scale, meshPrimitiveType);
    }

    public static Mesh CreateVertexMesh(List<Vector3> vertexList,/* Vector3 normal,*/ float vertexSize, float scale = 1f, PrimitiveType meshPrimitiveType = PrimitiveType.Cube)
    {
        if (vertexList == null) throw new System.ArgumentNullException("Vertex List cannot be null!");
        if (vertexList.Count == 0) throw new System.ArgumentException("Vertex List is empty!");
        //if (normal.sqrMagnitude == 0f) throw new System.ArgumentException("Normal vector cannot be the null vector!");
        if (vertexSize <= 0f) throw new System.ArgumentException("Vertex Size must be greater than zero!");
        if (scale <= 0f) throw new System.ArgumentException("Scale must be greater than zero!");

        Mesh vertexMesh;
        switch (meshPrimitiveType)
        {
            case PrimitiveType.Cube: vertexMesh = CubeMesh; break;
            case PrimitiveType.Sphere: vertexMesh = SphereMesh; break;
            case PrimitiveType.Capsule: vertexMesh = CapsuleMesh; break;
            default: throw new System.ArgumentException("Invalid Mesh Primitive Type (" + meshPrimitiveType.ToString() + ")!");
        }

        Vector3[] vertices = vertexMesh.vertices;
        Vector3[] normals = vertexMesh.normals;
        int[] indices = vertexMesh.GetIndices(0);

        List<Vector3> meshVertices = new List<Vector3>();
        List<Vector3> meshNormals = new List<Vector3>();
        List<int> meshIndices = new List<int>();
        for (int i = 0; i < vertexList.Count; i++)
        {
            meshVertices.AddRange(vertices.Select(v => (v * vertexSize * scale) + vertexList[i]));
            meshNormals.AddRange(normals);
            meshIndices.AddRange(indices.Select(index => index + vertices.Length * i));
        }

        Mesh mesh = new Mesh();
        mesh.indexFormat = meshVertices.Count < (2 >> 16) ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(meshVertices);
        mesh.SetNormals(meshNormals);
        mesh.SetIndices(meshIndices.ToArray(), MeshTopology.Triangles, 0);
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        return mesh;

        //// OLD CODE: generates circles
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