using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

//namespace Utils
//{
public static class MathUtils
{
    public static float Smootherstep(float a, float b, float v)
    {
        float x = Mathf.Clamp01((v - a) / (b - a));
        return x * x * x * (x * (x * 6f - 15f) + 10f);
    }

    public static float Smoothstep(float a, float b, float v)
    {
        float x = Mathf.Clamp01((v - a) / (b - a));
        return x * x * (3f - 2f * x);
    }

    public static float Cross2D(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    public struct Matrix3x2
    {
        float[,] values;

        public Matrix3x2(Vector3 a, Vector3 b)
        {
            values = new float[3, 2];
            values[0, 0] = a.x;
            values[1, 0] = a.y;
            values[2, 0] = a.z;
            values[0, 1] = b.x;
            values[1, 1] = b.y;
            values[2, 1] = b.z;
        }

        public static Vector2 operator *(Vector3 vec, Matrix3x2 mat)
        {
            return new Vector2(
                vec.x * mat.values[0, 0] + vec.y * mat.values[1, 0] + vec.z * mat.values[2, 0],
                vec.x * mat.values[0, 1] + vec.y * mat.values[1, 1] + vec.z * mat.values[2, 1]);

        }
    }
}

public static class MeshGenerator
{
    public delegate Vector3 CurveSampler(int curveIndex, float t);
    private delegate int SampleCountCalculator(int curveIndex);

    public enum PointShape { Sphere, Capsule, Cube }

    private static readonly Mesh SphereMesh;
    private static readonly Mesh CapsuleMesh;
    private static readonly Mesh CubeMesh;

    static MeshGenerator()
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

    public static Mesh CreateMesh(List<Vector3> vertices, List<Vector3> normals, int[] indices, MeshTopology topology, int submeshIndex, bool markNoLongerReadable)
    {
        Mesh mesh = new Mesh();
        mesh.indexFormat = vertices.Count < (2 >> 16) ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        if (normals != null) mesh.SetNormals(normals);
        mesh.SetIndices(indices, topology, submeshIndex);
        mesh.RecalculateBounds();
        mesh.UploadMeshData(markNoLongerReadable);
        return mesh;
    }

    public static Mesh CreatePointMesh(List<Vector2> pointList, float pointSize, PointShape shape)
    {
        return CreatePointMesh(pointList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), pointSize, shape);
    }

    public static Mesh CreatePointMesh(List<Vector4> pointList, float pointSize, PointShape shape)
    {
        return CreatePointMesh(pointList.Select(v => new Vector3(v.x, v.y, v.z)).ToList(), pointSize, shape);
    }

    public static Mesh CreatePointMesh(List<Vector3> pointList, float pointSize, PointShape shape)
    {
        if (pointList == null) { Debug.LogError("Point List cannot be null!"); return null; }
        if (pointList.Count == 0) { Debug.LogError("Point List is empty!"); return null; }

        Mesh pointShapeMesh;
        switch (shape)
        {
            case PointShape.Cube: pointShapeMesh = CubeMesh; break;
            case PointShape.Sphere: pointShapeMesh = SphereMesh; break;
            case PointShape.Capsule: pointShapeMesh = CapsuleMesh; break;
            default: throw new System.ArgumentException("Invalid Vertex Shape (" + shape.ToString() + ")!");
        }

        Vector3[] shapeVertices = pointShapeMesh.vertices;
        Vector3[] shapeNormals = pointShapeMesh.normals;
        int[] shapeIndices = pointShapeMesh.GetIndices(0);

        List<Vector3> meshVertices = new List<Vector3>(pointList.Count * shapeVertices.Length);
        List<Vector3> meshNormals = new List<Vector3>(pointList.Count * shapeNormals.Length);
        List<int> meshIndices = new List<int>(pointList.Count * shapeIndices.Length);
        for (int i = 0; i < pointList.Count; i++)
        {
            meshVertices.AddRange(shapeVertices.Select(v => (v * pointSize) + pointList[i]));
            meshNormals.AddRange(shapeNormals);
            meshIndices.AddRange(shapeIndices.Select(index => index + shapeVertices.Length * i));
        }

        return CreateMesh(meshVertices, meshNormals, meshIndices.ToArray(), MeshTopology.Triangles, 0, true);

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
        if (vertexList == null) { Debug.LogError("Vertex List cannot be null!"); return null; }
        if (vertexList.Count < 2) { Debug.LogError("Vertex List must have at least two vertices!"); return null; }

        int[] meshIndices = new int[(vertexList.Count - 1) * 2];

        for (int i = 0; i < vertexList.Count; i++)
        {
            if (i < (vertexList.Count - 1))
            {
                meshIndices[i * 2] = i;
                meshIndices[i * 2 + 1] = i + 1;
            }
        }

        return CreateMesh(vertexList, null, meshIndices, MeshTopology.Lines, 0, true);
    }


    public static Mesh CreateCurveMesh(GenericBezierSpline spline, float sampleDistance)
    {
        return CreateCurveMesh(spline, (int i) => CalculateCurveSampleCount(spline, i, sampleDistance));
    }

    public static Mesh CreateCurveMesh(GenericBezierSpline spline, int sampleCount)
    {
        return CreateCurveMesh(spline, (int i) => sampleCount);
    }

    private static Mesh CreateCurveMesh(GenericBezierSpline spline, SampleCountCalculator sampleCountCalculator)
    {
        if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

        List<Vector3> curveSampleList = new List<Vector3>(spline.CurveCount);
        for (int i = 0; i < spline.CurveCount; i++)
        {
            int sampleCount = sampleCountCalculator(i);
            for (int j = 0; j < sampleCount; j++)
            {
                float t = (float)j / sampleCount;
                curveSampleList.Add(spline.Evaluate(i, t));
            }
        }
        curveSampleList.Add(spline.Evaluate(spline.CurveCount - 1, 1f));
        return CreateLineMesh(curveSampleList);
    }


    public static Mesh CreateControlPolygonMesh(GenericBezierSpline spline)
    {
        if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

        IEnumerable<Vector3> ctrlPts = spline.GetControlPoints().Select(v => new Vector3(v.x, v.y, v.z));
        List<Vector3> meshVertexList = new List<Vector3>(ctrlPts);
        int[] meshIndices = new int[meshVertexList.Count * 2 - 2];
        for (int i = 0; i < (meshVertexList.Count - 1); i++)
        {
            int j = i * 2;
            meshIndices[j] = i;
            meshIndices[j + 1] = i + 1;
        }

        return CreateMesh(meshVertexList, null, meshIndices, MeshTopology.Lines, 0, true);
    }

    public static Mesh CreateHandleLineMesh(GenericBezierSpline spline)
    {
        if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

        IEnumerable<Vector3> ctrlPts = spline.GetControlPoints().Select(v => new Vector3(v.x, v.y, v.z));
        List<Vector3> meshVertexList = new List<Vector3>(ctrlPts);
        int[] meshIndices = new int[spline.CurveCount * 4];
        for (int i = 0; i < spline.CurveCount; i++)
        {
            int j = i * 4;
            int k = i * spline.Degree;
            meshIndices[j] = k;
            meshIndices[j + 1] = k + 1;
            meshIndices[j + 2] = k + spline.Degree - 1;
            meshIndices[j + 3] = k + spline.Degree;
        }

        return CreateMesh(meshVertexList, null, meshIndices, MeshTopology.Lines, 0, true);
    }

    public static Mesh CreateTangentMesh(GenericBezierSpline spline, float sampleDistance, float lineSize)
    {
        return CreateSampleLineMesh(spline, sampleDistance, lineSize, spline.GetTangent);
    }

    public static Mesh CreateInclinationMesh(GenericBezierSpline spline, float sampleDistance, float lineSize)
    {
        return CreateSampleLineMesh(spline, sampleDistance, lineSize, spline.GetInclination);
    }

    public static Mesh CreateMidpointMesh(GenericBezierSpline spline, float pointSize)
    {
        if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

        List<Vector3> midPointList = new List<Vector3>(spline.CurveCount);
        for (int i = 0; i < spline.CurveCount; i++)
        {
            midPointList.Add(spline.Evaluate(i, 0.5f));
        }
        return CreatePointMesh(midPointList, pointSize, PointShape.Capsule);
    }

    public static Mesh CreateInflectionPointMesh(CubicBezierSpline spline, float pointSize)
    {
        if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

        List<Vector3> inflectionPointList = new List<Vector3>(spline.CurveCount);
        for (int i = 0; i < spline.CurveCount; i++)
        {
            try
            {
                foreach (float infPt in spline.GetInflectionPoints(i).Distinct())
                {
                    inflectionPointList.Add(spline.Evaluate(i, infPt));
                }
            }
            catch (System.Exception) { /*Debug.LogException(e);*/ }
        }
        if (inflectionPointList.Count == 0) return null; /// No inflection points
        else return CreatePointMesh(inflectionPointList, pointSize, PointShape.Cube);
    }


    public static Mesh CreateSampleLineMesh(GenericBezierSpline spline, float sampleDistance, float lineSize, CurveSampler sampler)
    {
        return CreateSampleLineMesh(spline, lineSize, sampler, (int i) => CalculateCurveSampleCount(spline, i, sampleDistance));
    }

    public static Mesh CreateSampleLineMesh(GenericBezierSpline spline, int sampleCount, float lineSize, CurveSampler sampler)
    {
        return CreateSampleLineMesh(spline, lineSize, sampler, (int i) => sampleCount);
    }

    private static Mesh CreateSampleLineMesh(GenericBezierSpline spline, float lineSize, CurveSampler sampler, SampleCountCalculator sampleCountCalculator)
    {
        if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

        int count = spline.CurveCount * 2 * 3; /// min count
        List<Vector3> meshVertexList = new List<Vector3>(count);
        List<int> meshIndices = new List<int>(count);

        void SampleCurve(int i, float t)
        {
            Vector3 v = spline.Evaluate(i, t);
            Vector3 sample = sampler(i, t);
            int index = meshVertexList.Count;
            meshVertexList.Add(v);
            meshVertexList.Add(v + sample.normalized * lineSize);
            meshIndices.Add(index);
            meshIndices.Add(index + 1);
        }

        for (int i = 0; i < spline.CurveCount; i++)
        {
            int sampleCount = sampleCountCalculator(i);
            for (int j = 0; j < sampleCount; j++)
            {
                float t = (float)j / sampleCount;
                SampleCurve(i, t);
            }
        }
        SampleCurve(spline.CurveCount - 1, 1f);

        return CreateMesh(meshVertexList, null, meshIndices.ToArray(), MeshTopology.Lines, 0, true);
    }


    private static float Coarse2DCurveLength(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        return 0.66667f * (d - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude + (d - c).magnitude);
    }

    private static float Coarse2DCurveLength(Vector2 a, Vector2 b, Vector2 c)
    {
        return 0.66667f * (c - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude);
    }

    private static float Coarse3DCurveLength(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        return 0.66667f * (d - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude + (d - c).magnitude);
    }

    private static float Coarse3DCurveLength(Vector3 a, Vector3 b, Vector3 c)
    {
        return 0.66667f * (c - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude);
    }

    private static int CalculateCurveSampleCount(GenericBezierSpline spline, int curveIndex, float sampleDistance)
    {
        float length;
        if (spline is CubicBezierSpline2D)
        {
            Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XY);
            length = Coarse2DCurveLength(p[0], p[1], p[2], p[3]);
        }
        else if (spline is CubicBezierSpline3D)
        {
            //Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XZ);
            Vector4[] p = spline.GetControlPoints(curveIndex);
            length = Coarse3DCurveLength(p[0], p[1], p[2], p[3]);
        }
        else if (spline is QuadraticBezierSpline2D)
        {
            Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XY);
            length = Coarse2DCurveLength(p[0], p[1], p[2]);
        }
        else if (spline is QuadraticBezierSpline3D)
        {
            //Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XZ);
            Vector4[] p = spline.GetControlPoints(curveIndex);
            length = Coarse3DCurveLength(p[0], p[1], p[2]);
        }
        else
        {
            throw new System.InvalidOperationException("Unexpected spline type!");
        }

        return Mathf.CeilToInt(length / sampleDistance);
    }
}

public static class TextureUtils
{
    public static RenderTexture CreateRenderTexture(int width, int height, RenderTextureFormat format,
        RenderTextureReadWrite colorMode = RenderTextureReadWrite.Linear,
        FilterMode filterMode = FilterMode.Bilinear,
        TextureWrapMode wrapMode = TextureWrapMode.Clamp,
        int anisioLevel = 1,
        bool randomWrite = true)
    {
        RenderTexture tex = new RenderTexture(width, height, 0, format, colorMode)
        {
            enableRandomWrite = randomWrite,
            filterMode = filterMode,
            anisoLevel = anisioLevel,
            wrapMode = wrapMode
        };
        tex.Create();
        return tex;
    }

    public static void ExportRenderTexture(RenderTexture renderTex, string filepath, TextureFormat format)
    {
        RenderTexture activeRenderTarget = RenderTexture.active;
        RenderTexture.active = renderTex;
        Texture2D outTex = new Texture2D(renderTex.width, renderTex.height, format, false, true);
        outTex.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
        outTex.Apply();
        byte[] data = outTex.EncodeToJPG(100);
        System.IO.File.WriteAllBytes(filepath, data);

        RenderTexture.active = activeRenderTarget;
    }
}

public static class GUIUtils
{
    public class SliderConfig
    {
        public float min;
        public float max;
        public float defaultValue;
        public bool showValue;
        public GUIStyle sliderStyle;
        public GUIStyle thumbStyle;

        public SliderConfig(float min, float max, float defaultValue, bool showValue)
        {
            this.min = min;
            this.max = max;
            this.defaultValue = defaultValue;
            this.showValue = showValue;
            sliderStyle = GUI.skin.horizontalSlider;
            thumbStyle = GUI.skin.horizontalSliderThumb;
        }
    }

    public static SliderConfig Slider(float min, float max, float defaultValue, bool showValue = true) { return new SliderConfig(min, max, defaultValue, showValue); }

    public static GUIStyle BoldLabelStyle { get => new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold }; }
    public static GUIStyle SectionTitleStyle { get => GetCustom("sectionTitle"); set => SetCustom("sectionTitle", value); }
    public static GUIStyle SplineTitleStyle { get => GetCustom("splineTitle"); set => SetCustom("splineTitle", value); }
    public static GUIStyle VectorLabelStyle { get => GetCustom("vectorLabel"); set => SetCustom("vectorLabel", value); }
    public static GUIStyle VectorElementLabelStyle { get => GetCustom("vectorElementLabel"); set => SetCustom("vectorElementLabel", value); }
    public static GUIStyle VectorElementFieldStyle { get => GetCustom("vectorElementField"); set => SetCustom("vectorElementField", value); }
    public static GUIStyle ValueFieldLabelStyle { get => GetCustom("valueFieldLabel"); set => SetCustom("valueFieldLabel", value); }
    public static GUIStyle ValueFieldStyle { get => GetCustom("valueField"); set => SetCustom("valueField", value); }
    public static GUIStyle ColorFieldStyle { get => GetCustom("colorField"); set => SetCustom("colorField", value); }
    public static GUIStyle ColorFieldValueStyle { get => GetCustom("colorFieldValue"); set => SetCustom("colorFieldValue", value); }
    public static GUIStyle HorizontalSliderValueStyle { get => GetCustom("horSliderValue"); set => SetCustom("horSliderValue", value); }

    public static GUIStyle GetCustom(string styleName)
    {
        return GUI.skin.FindStyle(styleName);
    }

    public static void SetCustom(string styleName, GUIStyle style)
    {
        for (int i = 0; i < GUI.skin.customStyles.Length; i++)
        {
            if (GUI.skin.customStyles[i].name.Equals(styleName))
            {
                GUI.skin.customStyles[i] = new GUIStyle(style);
                GUI.skin.customStyles[i].name = styleName;
                break;
            }
        }
    }

    public static bool DoButtonAction(GUIContent guiContent, System.Action action, params GUILayoutOption[] options)
    {
        if (GUILayout.Button(guiContent, options)) { action.Invoke(); return true; }
        return false;
    }

    public static bool DoButtonAction(string label, System.Action action, params GUILayoutOption[] options)
    {
        return DoButtonAction(new GUIContent(label, string.Empty), action, options);
    }

    public static void DoToggleButton(GUIContent guiContent, ref bool variable, params GUILayoutOption[] options)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.normal.textColor = variable ? Color.green : style.normal.textColor;
        style.hover.textColor = style.normal.textColor;
        if (GUILayout.Button(guiContent, style, options)) variable = !variable;
    }

    public static void DoToggleButton(string label, ref bool variable, params GUILayoutOption[] options)
    {
        DoToggleButton(new GUIContent(label, string.Empty), ref variable, options);
    }

    public static void DoIntField(GUIContent guiContent, ref int variable, GUIStyle labelStyle, GUIStyle fieldStyle)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, labelStyle);
        string text = variable.ToString("G0", System.Globalization.CultureInfo.CreateSpecificCulture("en-US"));
        text = GUILayout.TextField(text, fieldStyle);
        try
        {
            variable = int.Parse(text);
        }
        catch (System.Exception)
        {
            variable = 0;
        }
        GUILayout.EndHorizontal();
    }

    public static void DoIntField(GUIContent guiContent, ref int variable)
    {
        DoIntField(guiContent, ref variable, ValueFieldLabelStyle, ValueFieldStyle);
    }

    public static void DoIntField(string label, ref int variable)
    {
        DoIntField(new GUIContent(label, string.Empty), ref variable, ValueFieldLabelStyle, ValueFieldStyle);
    }

    public static void DoIntField(string label, ref int variable, GUIStyle labelStyle, GUIStyle fieldStyle)
    {
        DoIntField(new GUIContent(label, string.Empty), ref variable, labelStyle, fieldStyle);
    }

    public static void DoFloatField(GUIContent guiContent, ref float variable, GUIStyle labelStyle, GUIStyle fieldStyle, SliderConfig slider = null)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, labelStyle);

        if (slider != null)
        {
            variable = GUILayout.HorizontalSlider(variable, slider.min, slider.max, slider.sliderStyle, slider.thumbStyle);
        }

        if (slider == null || slider.showValue)
        {
            string text = variable.ToString("F03", System.Globalization.CultureInfo.CreateSpecificCulture("en-US"));
            text = GUILayout.TextField(text, fieldStyle);
            try
            {
                variable = float.Parse(text);
            }
            catch (System.Exception)
            {
                variable = slider == null ? 0f : slider.defaultValue;
            }
        }

        GUILayout.EndHorizontal();
    }

    public static void DoFloatField(GUIContent guiContent, ref float variable, SliderConfig slider = null)
    {
        DoFloatField(guiContent, ref variable, ValueFieldLabelStyle, ValueFieldStyle, slider);
    }

    public static void DoFloatField(string label, ref float variable, SliderConfig slider = null)
    {
        DoFloatField(label, ref variable, ValueFieldLabelStyle, ValueFieldStyle, slider);
    }

    public static void DoFloatField(string label, ref float variable, GUIStyle labelStyle, GUIStyle fieldStyle, SliderConfig slider = null)
    {
        DoFloatField(new GUIContent(label, string.Empty), ref variable, labelStyle, fieldStyle, slider);
    }

    public static void DoVectorField(GUIContent guiContent, ref Vector4 variable, params GUILayoutOption[] labelOptions)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, VectorLabelStyle, labelOptions);
        float x = variable.x, y = variable.y, z = variable.z, w = variable.w;
        DoFloatField("x", ref x, VectorElementLabelStyle, VectorElementFieldStyle);
        DoFloatField("y", ref y, VectorElementLabelStyle, VectorElementFieldStyle);
        DoFloatField("z", ref z, VectorElementLabelStyle, VectorElementFieldStyle);
        DoFloatField("w", ref w, VectorElementLabelStyle, VectorElementFieldStyle);
        variable = new Vector4(x, y, z, w);
        GUILayout.EndHorizontal();
    }

    public static void DoVectorField(GUIContent guiContent, ref Vector3 variable, params GUILayoutOption[] labelOptions)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, VectorLabelStyle, labelOptions);
        float x = variable.x, y = variable.y, z = variable.z;
        GUILayoutOption labelWidth = GUILayout.Width(12f);
        DoFloatField("x", ref x, VectorElementLabelStyle, VectorElementFieldStyle);
        DoFloatField("y", ref y, VectorElementLabelStyle, VectorElementFieldStyle);
        DoFloatField("z", ref z, VectorElementLabelStyle, VectorElementFieldStyle);
        variable = new Vector3(x, y, z);
        GUILayout.EndHorizontal();
    }

    public static void DoVectorField(GUIContent guiContent, ref Vector2 variable, params GUILayoutOption[] labelOptions)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, VectorLabelStyle, labelOptions);
        float x = variable.x, y = variable.y;
        GUILayoutOption labelWidth = GUILayout.Width(12f);
        DoFloatField("x", ref x, VectorElementLabelStyle, VectorElementFieldStyle);
        DoFloatField("y", ref y, VectorElementLabelStyle, VectorElementFieldStyle);
        variable = new Vector2(x, y);
        GUILayout.EndHorizontal();
    }

    public static void DoVectorField(string label, ref Vector4 variable, params GUILayoutOption[] options)
    {
        DoVectorField(new GUIContent(label, string.Empty), ref variable, options);
    }

    public static void DoVectorField(string label, ref Vector3 variable, params GUILayoutOption[] options)
    {
        DoVectorField(new GUIContent(label, string.Empty), ref variable, options);
    }

    public static void DoVectorField(string label, ref Vector2 variable, params GUILayoutOption[] options)
    {
        DoVectorField(new GUIContent(label, string.Empty), ref variable, options);
    }

    public static void DoHorizontalLabels(string[] labels, params GUILayoutOption[] labelOptions)
    {
        GUILayout.BeginHorizontal();
        foreach (string text in labels)
            GUILayout.Label(text, labelOptions);
        GUILayout.EndHorizontal();
    }

    public static void DoChannelSelector(string[] labels, ref Vector4 channels)
    {
        bool r = channels.x > 0, g = channels.y > 0, b = channels.z > 0, a = channels.w > 0;
        GUILayout.BeginHorizontal();
        DoToggleButton(labels[0], ref r);
        DoToggleButton(labels[1], ref g);
        DoToggleButton(labels[2], ref b);
        DoToggleButton(labels[3], ref a);
        GUILayout.EndHorizontal();
        channels.x = r ? 1f : 0f;
        channels.y = g ? 1f : 0f;
        channels.z = b ? 1f : 0f;
        channels.w = a ? 1f : 0f;
    }

    public static bool DoSectionTitle(bool foldout, string label)
    {
        return DoSectionTitle(foldout, label, SectionTitleStyle);
    }

    public static bool DoSectionTitle(bool foldout, string label, GUIStyle labelStyle)
    {
        GUIContent content = new GUIContent(label, "Click to " + (foldout ? "fold." : "unfold."));
        GUIStyle style = new GUIStyle(labelStyle);
        Rect rect = GUILayoutUtility.GetRect(content, style);
        Event current = Event.current;
        if (rect.Contains(current.mousePosition))
        {
            if (current.type == EventType.Repaint)
            {
                style.normal = labelStyle.hover;
            }
            if (current.type == EventType.MouseUp)
            {
                if (Input.GetKeyUp(KeyCode.Mouse0))
                {
                    current.Use();
                    foldout = !foldout;
                }
            }
        }
        GUI.Label(rect, content, style);
        return foldout;
    }

    //public static void DoColorField(ref Color color)
    //{
    //    GUILayout.BeginHorizontal();
    //    ShowColor(color);

    //    /// Hex
    //    string hexColor = ColorUtility.ToHtmlStringRGBA(color);
    //    hexColor = GUILayout.TextField("#" + hexColor, ColorFieldValueStyle);
    //    if (ColorUtility.TryParseHtmlString(hexColor, out Color outColor))
    //    {
    //        color = outColor;
    //    }

    //    GUILayout.EndHorizontal();
    //}

    public static void DoColorField(ref Color color, ref string hexString)
    {
        GUILayout.BeginHorizontal();
        int id = GUIUtility.GetControlID(FocusType.Keyboard) + 1;
        hexString = GUILayout.TextField(hexString, 9, ColorFieldValueStyle).ToUpper();
        Event e = Event.current;
        bool enter = e.isKey && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
        bool parse = GUIUtility.keyboardControl != id || enter;
        if (parse)
        {
            if (ColorUtility.TryParseHtmlString(hexString, out Color outColor))
            {
                if (color != outColor)
                {
                    color = outColor;
                    GUI.changed = true; /// We have to force it.
                }
            }
            else
            {
                hexString = "#" + ColorUtility.ToHtmlStringRGBA(color); /// If the parse fails, resets the string.
            }
        }

        ShowColor(color);
        GUILayout.EndHorizontal();
    }

    private static void ShowColor(Color color)
    {
        /// Color
        Rect r1 = GUILayoutUtility.GetRect(GUIContent.none, ColorFieldStyle);
        Color hue = new Color(color.r, color.g, color.b, GUI.enabled ? 1f : 0.5f) * GUI.color;
        GUI.DrawTexture(r1, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, hue, 0, 2);

        /// Alpha
        Rect r2 = GUILayoutUtility.GetRect(GUIContent.none, ColorFieldStyle, GUILayout.Width(20));
        Color alpha = new Color(color.a, color.a, color.a, GUI.enabled ? 1f : 0.5f) * GUI.color;
        GUI.DrawTexture(r2, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, alpha, 0, 2);
    }
}

#if UNITY_EDITOR
public static class EditorUtils
{
    public static void DoPathLayout(GenericBezierSpline s)
    {
        if (s == null) return;

        DoOffsetLayout(s);
        DoPathElementLayout("Curve", ref s.renderCurve, s.curve);
        DoPathElementLayout("Handle Line", ref s.renderHandleLine, s.handleLine);
        DoPathElementLayout("Polyline", ref s.renderLine, s.line);
        DoPathElementLayout("Ctrl Poly", ref s.renderControlPolygon, s.controlPolygon);
        DoPathElementLayout("Normal", ref s.renderNormal, s.normal);
        DoPathElementLayout("Tangent", ref s.renderTangent, s.tangent);
        DoPathElementLayout("Anchor", ref s.renderVertex, s.vertex);
        DoPathElementLayout("Handle", ref s.renderHandle, s.handle);
        DoPathElementLayout("Midpoint", ref s.renderMidpoint, s.midpoint);
        if (s is CubicBezierSpline)
        {
            CubicBezierSpline c = s as CubicBezierSpline;
            DoPathElementLayout("Inflection Point", ref c.renderInflectionPoint, c.inflectionPoint);
        }
    }

    private static void DoOffsetLayout(GenericBezierSpline s)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.indentLevel++;
        s.position = EditorGUILayout.Vector3Field("Offset", s.position);
        EditorGUI.indentLevel--;
        EditorGUILayout.EndHorizontal();
    }

    private static void DoPathElementLayout(string label, ref bool renderField, RenderableObject renderableObj)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.indentLevel++;
        EditorGUILayout.PrefixLabel(label);
        EditorGUI.indentLevel--;
        float w = EditorGUIUtility.currentViewWidth - EditorGUIUtility.labelWidth - 75;
        DoToggle("Render", ref renderField, w * 0.2f);
        DoToggle("Depth", ref renderableObj.depthTest, w * 0.2f);
        DoColor("Color", ref renderableObj.color, w * 0.6f);
        EditorGUILayout.EndHorizontal();
    }

    private static void DoToggle(string label, ref bool field, float width)
    {
        EditorGUILayout.LabelField(label, GUILayout.Width(width - 10));
        field = EditorGUILayout.Toggle(field, GUILayout.Width(10));
        EditorGUILayout.Space();
    }

    private static void DoColor(string label, ref Color field, float width)
    {
        EditorGUILayout.LabelField(label, GUILayout.Width(width * 0.2f));
        field = EditorGUILayout.ColorField(field, GUILayout.Width(width * 0.8f));
        EditorGUILayout.Space();
    }
}
#endif

//public static class VectorUtils
//{
//    public static float[] ToFloat2(this Vector2 vec)
//    {
//        return new float[] { vec.x, vec.y };
//    }

//    public static float[] ToFloat2(this Vector3 vec)
//    {
//        return new float[] { vec.x, vec.y };
//    }

//    public static float[] ToFloat3(this Vector2 vec)
//    {
//        return new float[] { vec.x, vec.y, 0f };
//    }

//    public static float[] ToFloat3(this Vector3 vec)
//    {
//        return new float[] { vec.x, vec.y, vec.z };
//    }
//}
//}