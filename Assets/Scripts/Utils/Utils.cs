using System.Collections;
using System.Collections.Generic;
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
    public static GUIStyle BoldLabelStyle { get => new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold }; }

    public static GUIStyle SectionTitleStyle { get => GUI.skin.FindStyle("sectionTitle"); }

    public static GUIStyle VectorLabelStyle { get => GUI.skin.FindStyle("vectorLabel"); }

    public static void DoButtonAction(GUIContent guiContent, System.Action action, params GUILayoutOption[] options)
    {
        if (GUILayout.Button(guiContent, options)) action.Invoke();
    }

    public static void DoButtonAction(string label, System.Action action, params GUILayoutOption[] options)
    {
        DoButtonAction(new GUIContent(label, string.Empty), action, options);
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

    public static void DoIntField(GUIContent guiContent, ref int variable, params GUILayoutOption[] labelOptions)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, labelOptions);
        GUIStyle style = new GUIStyle(GUI.skin.textField) { fixedWidth = 45f };
        if (int.TryParse(GUILayout.TextField(variable.ToString(), style), out int result))
        {
            variable = result;
        }
        else
        {
            variable = 0;
        }
        GUILayout.EndHorizontal();
    }

    public static void DoIntField(string label, ref int variable, params GUILayoutOption[] labelOptions)
    {
        DoIntField(new GUIContent(label, string.Empty), ref variable, labelOptions);
    }

    public static void DoFloatField(GUIContent guiContent, ref float variable, params GUILayoutOption[] labelOptions)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, labelOptions);
        GUIStyle style = new GUIStyle(GUI.skin.textField) { fixedWidth = 45f };
        if (float.TryParse(GUILayout.TextField(variable.ToString("F03", System.Globalization.CultureInfo.CreateSpecificCulture("en-US")), style), out float result))
        {
            variable = result;
        }
        else
        {
            variable = 0f;
        }
        GUILayout.EndHorizontal();
    }

    public static void DoFloatField(string label, ref float variable, params GUILayoutOption[] labelOptions)
    {
        DoFloatField(new GUIContent(label, string.Empty), ref variable, labelOptions);
    }

    public static void DoVectorField(GUIContent guiContent, ref Vector4 variable, params GUILayoutOption[] labelOptions)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent, VectorLabelStyle, labelOptions);
        float x = variable.x, y = variable.y, z = variable.z, w = variable.w;
        GUILayoutOption labelWidth = GUILayout.Width(12f);
        DoFloatField("x", ref x, labelWidth);
        DoFloatField("y", ref y, labelWidth);
        DoFloatField("z", ref z, labelWidth);
        DoFloatField("w", ref w, labelWidth);
        variable = new Vector4(x, y, z, w);
        GUILayout.EndHorizontal();
    }

    public static void DoVectorField(string label, ref Vector4 variable, params GUILayoutOption[] options)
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

    public static void DoChannelSelector(ref Vector4 channels)
    {
        bool r = channels.x > 0, g = channels.y > 0, b = channels.z > 0, a = channels.w > 0;

        GUILayout.BeginHorizontal();
        DoToggleButton("Displacement", ref r);
        DoToggleButton("Distance", ref g);
        DoToggleButton("Height", ref b);
        DoToggleButton("Curvature", ref a);
        GUILayout.EndHorizontal();

        channels.x = r ? 1f : 0f;
        channels.y = g ? 1f : 0f;
        channels.z = b ? 1f : 0f;
        channels.w = a ? 1f : 0f;
    }

    public static bool DoSectionTitle(bool foldout, string label)
    {
        GUIContent content = new GUIContent(label, "Click to " + (foldout ? "fold." : "unfold."));
        GUIStyle style = new GUIStyle(SectionTitleStyle);
        Rect rect = GUILayoutUtility.GetRect(content, style);
        Event current = Event.current;
        if (rect.Contains(current.mousePosition))
        {
            if (current.type == EventType.Repaint)
            {
                style.normal = SectionTitleStyle.hover;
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
        //if (!foldout)
        //{
        //    style.normal.background = GUI.skin.textField.normal.background;
        //}
        GUI.Label(rect, content, style);
        return foldout;
    }
}

#if UNITY_EDITOR
public static class EditorUtils
{
    public static void DoPathLayout(GenericBezierSpline s)
    {
        if (s == null) return;

        DoOffsetLayout(s);
        DoPathElementLayout("Curves", ref s.renderCurve, s.curve);
        DoPathElementLayout("Anchors", ref s.renderVertex, s.vertex);
        DoPathElementLayout("Handle", ref s.renderHandle, s.handle);
        DoPathElementLayout("Handle Lines", ref s.renderHandleLine, s.handleLine);
        DoPathElementLayout("Ctrl Poly", ref s.renderControlPolygon, s.controlPolygon);
        DoPathElementLayout("Polyline", ref s.renderLine, s.line);
        DoPathElementLayout("Middle Point", ref s.renderMiddlePoint, s.middlePoint);
        DoPathElementLayout("Tangent", ref s.renderTangent, s.tangent);
        DoPathElementLayout("Normal", ref s.renderNormal, s.normal);
        if (s is CubicBezierSpline)
        {
            CubicBezierSpline c = s as CubicBezierSpline;
            DoPathElementLayout("Inflection Points", ref c.renderInflectionPoint, c.inflectionPoint);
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