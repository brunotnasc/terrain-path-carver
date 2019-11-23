using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

public abstract class RenderableLine2D
{
    public GameObject Parent { get; private set; }
    public GameObject VertexPrefab { get; private set; }
    public Material VertexMaterial { get; private set; }
    public Color Color { get; private set; }

    private Material lineMaterial;
    private Mesh mesh;

    protected RenderableLine2D(GameObject vertexPrefab, Color color, string name)
    {
        Parent = new GameObject(name);
        VertexPrefab = vertexPrefab;
        VertexMaterial = new Material(vertexPrefab.GetComponent<MeshRenderer>().sharedMaterial) { color = color };
        Color = color;
        lineMaterial = GetLineMaterial(color, false);
    }

    public static Material GetLineMaterial(Color color, bool lineDepthTest)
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

    public void Render()
    {
        if (mesh == null) return;

        lineMaterial.SetPass(0);
        lineMaterial.color = Color;
        Graphics.DrawMeshNow(mesh, Parent.transform.localToWorldMatrix);
    }

    public abstract void Add(float x, float y);

    public abstract void UpdateMesh();

    protected void SetMesh(List<Vector3> vertices, int[] indices)
    {
        mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetIndices(indices, MeshTopology.Lines, 0);
        mesh.UploadMeshData(true);
    }

    protected GameObject GetNewVertexObject(Vector2 position, string name)
    {
        GameObject vertex = GameObject.Instantiate(VertexPrefab, new Vector3(position.x, position.y, 0f), Quaternion.identity, Parent.transform);
        vertex.name = name;
        vertex.GetComponent<MeshRenderer>().material = VertexMaterial;
        return vertex;
    }

    public virtual void Clear()
    {
        GameObject.Destroy(Parent);
    }
}

public class Polyline2D : RenderableLine2D
{
    public List<Vector2> vertices = new List<Vector2>();
    public List<GameObject> vertexObjects = new List<GameObject>();

    public Polyline2D(GameObject prefab, Color color) : base(prefab, color, "Polyline") { }

    public override void Add(float x, float y)
    {
        Vector2 position = new Vector2(x, y);
        vertices.Add(position);
        vertexObjects.Add(GetNewVertexObject(position, "Vertex_" + vertices.Count.ToString()));
    }

    public override void Clear()
    {
        vertices.Clear();
        foreach (GameObject go in vertexObjects)
        {
            GameObject.Destroy(go);
        }
        vertexObjects.Clear();
        base.Clear();
    }

    public override void UpdateMesh()
    {
        Vector3[] vert = new Vector3[vertices.Count];
        int[] ind = new int[(vertices.Count - 1) * 2];

        for (int i = 0; i < vertices.Count; i++)
        {
            vert[i] = vertices[i];

            if (i < (vertices.Count - 1))
            {
                ind[i * 2] = i;
                ind[i * 2 + 1] = i + 1;
            }
        }

        SetMesh(vert.ToList(), ind);
    }
}

[System.Serializable]
public class Bezier2D : RenderableLine2D
{
    public List<Vector2> anchors = new List<Vector2>();
    public List<Vector2> handles = new List<Vector2>();

    private List<GameObject> vertexObjects = new List<GameObject>();

    public Bezier2D(Polyline2D polyline, float smoothness) : base(polyline.VertexPrefab, polyline.Color, "Bezier Spline")
    {
        anchors.AddRange(polyline.vertices);
        UpdateHandles(smoothness);
        UpdateMesh();

        //foreach(Vector2 a in anchors)
        //{

        //}
        //foreach (Vector2 h in handles)
        //{

        //}
    }

    public void UpdateHandles(float smoothness)
    {
        handles.Clear();

        for (int i = 0; i < (anchors.Count - 1); i++)
        {
            Vector2 lineSeg = (anchors[i + 1] - anchors[i]);
            Vector2 prevDir = i > 0 ? (anchors[i] - anchors[i - 1]) : lineSeg;
            Vector2 nextDir = i < (anchors.Count - 2) ? (anchors[i + 2] - anchors[i + 1]) : lineSeg;

            float handleDistance = lineSeg.magnitude * smoothness * 0.5f;
            handles.Add(anchors[i] + (lineSeg + prevDir).normalized * handleDistance);
            handles.Add(anchors[i + 1] - (lineSeg + nextDir).normalized * handleDistance);
        }
    }

    public override void Add(float x, float y)
    {
        throw new System.NotImplementedException();
    }

    public override void UpdateMesh()
    {
        List<Vector2> vertices = new List<Vector2>();

        for (int i = 0; i < (anchors.Count - 1); i++)
        {
            for (int j = 0; j < 50; j++)
            {
                float t = (float)j / 50;
                vertices.Add(Evaluate(i, t));
            }
        }
        vertices.Add(anchors.Last());

        Vector3[] vert = new Vector3[vertices.Count];
        int[] ind = new int[(vertices.Count - 1) * 2];

        for (int i = 0; i < vertices.Count; i++)
        {
            vert[i] = vertices[i];

            if (i < (vertices.Count - 1))
            {
                ind[i * 2] = i;
                ind[i * 2 + 1] = i + 1;
            }
        }

        SetMesh(vert.ToList(), ind);
    }

    public Vector2 Evaluate(int curveIndex, float t)
    {
        Vector3 p0 = anchors[curveIndex];
        Vector3 p1 = handles[curveIndex * 2];
        Vector3 p2 = handles[curveIndex * 2 + 1];
        Vector3 p3 = anchors[curveIndex + 1];

        float c = (1f - t);
        return
            c * c * c * p0 + /// (1 - t)^3
            3 * t * c * c * p1 + /// 3t * (1 - t)^2
            3 * t * t * c * p2 + /// 3t^2 * (1 - t)
            t * t * t * p3;  /// t^3
    }
    public override void Clear()
    {
        anchors.Clear();
        handles.Clear();
        foreach (GameObject go in vertexObjects)
        {
            GameObject.Destroy(go);
        }
        vertexObjects.Clear();
        base.Clear();
    }
}