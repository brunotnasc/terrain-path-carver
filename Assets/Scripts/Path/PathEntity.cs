using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

[System.Serializable]
public class PathEntity
{
    private CubicBezierSpline3D spline;


    public PathEntity(CubicBezierSpline3D spline) { this.spline = spline; }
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