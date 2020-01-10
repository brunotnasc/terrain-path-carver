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
}

public static class GUIUtils
{
    public static GUIStyle BoldLabelStyle { get => new GUIStyle(GUI.skin.textArea) { fontStyle = FontStyle.Bold }; }

    public static void DoToggleButton(GUIContent guiContent, ref bool variable, params GUILayoutOption[] options)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.normal.textColor = variable ? Color.green : style.normal.textColor;
        style.hover.textColor = style.normal.textColor;
        if (GUILayout.Button(guiContent, style, options)) variable = !variable;
    }

    public static void DoToggleButton(string text, ref bool variable, params GUILayoutOption[] options)
    {
        DoToggleButton(new GUIContent(text, string.Empty), ref variable, options);
    }

    public static void DoIntField(GUIContent guiContent, ref int variable, params GUILayoutOption[] options)
    {
        GUILayout.BeginHorizontal(options);
        GUILayout.Label(guiContent.text);
        GUIStyle style = new GUIStyle(GUI.skin.textField) { fixedWidth = 50f };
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

    public static void DoIntField(string text, ref int variable, params GUILayoutOption[] options)
    {
        DoIntField(new GUIContent(text, string.Empty), ref variable, options);
    }

    public static void DoFloatField(GUIContent guiContent, ref float variable, params GUILayoutOption[] options)
    {
        GUILayout.BeginHorizontal(options);
        GUILayout.Label(guiContent.text);
        GUIStyle style = new GUIStyle(GUI.skin.textField) { fixedWidth = 50f };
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

    public static void DoFloatField(string text, ref float variable, params GUILayoutOption[] options)
    {
        DoFloatField(new GUIContent(text, string.Empty), ref variable, options);
    }

    public static void DoVectorField(GUIContent guiContent, ref Vector4 variable, params GUILayoutOption[] options)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(guiContent.text, options);
        float x = variable.x, y = variable.y, z = variable.z, w = variable.w;
        GUILayoutOption width = GUILayout.Width(20f);
        DoFloatField("x", ref x, width);
        DoFloatField("y", ref y, width);
        DoFloatField("z", ref z, width);
        DoFloatField("w", ref w, width);
        variable = new Vector4(x, y, z, w);
        GUILayout.EndHorizontal();
    }

    public static void DoVectorField(string text, ref Vector4 variable, params GUILayoutOption[] options)
    {
        DoVectorField(new GUIContent(text, string.Empty), ref variable, options);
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