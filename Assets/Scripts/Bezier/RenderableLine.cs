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
    public float meshPointSize = 1.0f;
    public float meshSampleDistance = 1.0f;
    public Vector3 position = Vector3.zero;
    public Vector3 scale = Vector3.one;
    public Quaternion rotation = Quaternion.identity;
    public Matrix4x4 TRS { get => Matrix4x4.TRS(position, rotation, scale); }

    public RenderableObject line;
    public RenderableObject vertex;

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

    public abstract void UpdateMeshes(float pointSize, float sampleDistance);

    public abstract void Clear();
}

/// <summary>
/// 
/// </summary>
public class RenderableObject
{
    [System.Serializable]
    public struct RenderingConfig
    {
        public Vector4 color; /// Using Vector4 because it is serializable.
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
}