using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[System.Serializable]
public class PathEntity
{
    public int VertexCount { get => spline.vertexList.Count; }
    private GenericBezierSpline spline;


    public PathEntity(GenericBezierSpline spline) { this.spline = spline; }

    public void PushVertex(Vector3 vertex) => spline.PushVertex(vertex);
    public Vector3 PopVertex() => spline.PopVertex();
}

/*
#if UNITY_EDITOR
[CustomPropertyDrawer(typeof(PathEntity))]
public class PathEntityDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        base.OnGUI(position, property, label);

        //EditorGUI.BeginProperty(position, label, property);

        ////Rect vert = new Rect(position.x, position.y, 30, position.height)

        //EditorGUI.PropertyField(position, property.FindPropertyRelative("spline.vertices"), GUIContent.none);

        //EditorGUI.EndProperty();
    }
}
#endif
*/
