using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

[RequireComponent(typeof(PathEditor))]
public class PathManager : MonoBehaviour
{
    public KeyCode createPath = KeyCode.F3;
    public KeyCode clearPaths = KeyCode.F5;
    public float smoothness = 0.5f;
    public float maxLateralInclination = 1f;
    public float inclinationMultiplier = 1f;
    public GeometricContinuity continuity = GeometricContinuity.G1;
    public float anchorSize = 1f;

    public List<GenericBezierSpline> paths = new List<GenericBezierSpline>();

    private PathEditor pathEditor;
    private PathBaker pathBaker;

    private void Start()
    {
        pathEditor = GetComponent<PathEditor>();
        pathBaker = GetComponent<PathBaker>();

        pathEditor.OnAction += HandleAction;
        pathEditor.OnPathCreated += (GenericBezierSpline p) => { if (p.vertexList.Count > 0) paths.Add(p); }; /// Add new path.
        pathEditor.OnPathEdited += (GenericBezierSpline p) => { if (p.vertexList.Count == 0) paths.Remove(p); }; /// Remove edited path with no vertices.
    }

    private void Update()
    {
        if (Input.GetKeyUp(createPath))
        {
            pathEditor.CreatePathCubic3D(smoothness, maxLateralInclination, inclinationMultiplier, continuity);
        }

        if (Input.GetKeyUp(clearPaths))
        {
            paths.Clear();
        }
    }

    private void OnRenderObject()
    {
        foreach (GenericBezierSpline p in paths)
        {
            p.Render();
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(500, 10, 300, 150), GUI.skin.textField);
        pathEditor.DrawGUI();

        //if (GUILayout.Button("Fix1"))
        //{
        //    QuadraticBezierSpline3D b = paths.First(p => p is QuadraticBezierSpline) as QuadraticBezierSpline3D;

        //    for (int i = 1; i < b.CurveCount; i += 2)
        //    {
        //        b.AlignHandlesYAxis(i);
        //    }
        //    b.UpdateMeshes(1f);
        //}

        //if (GUILayout.Button("Fix2"))
        //{
        //    QuadraticBezierSpline3D b = paths.First(p => p is QuadraticBezierSpline) as QuadraticBezierSpline3D;

        //    for (int i = 2; i < b.CurveCount; i += 2)
        //    {
        //        b.AlignHandlesYAxis(i);
        //    }
        //    b.UpdateMeshes(1f);
        //}

        GUILayout.EndArea();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            foreach (GenericBezierSpline p in paths)
            {
                if (p is CubicBezierSpline)
                {
                    p.UpdateHandles(smoothness, continuity);
                    p.UpdateCurvatures(maxLateralInclination, inclinationMultiplier);
                }
                p.UpdateMeshes(anchorSize);
            }
            ProceduralTerrain terrain = FindObjectOfType<ProceduralTerrain>();
            if (pathBaker != null)
                pathBaker.BakePath(paths.Where(p => p is CubicBezierSpline && p.isActive).ToList(), terrain);
        }
    }

    private void HandleAction(GenericBezierSpline path, PathEditor.Mode mode, PathEditor.Action action)
    {
        //Debug.Log("Handle action!");
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(PathManager))]
public class PathManagerEditor : Editor
{
    private PathManager pathManager;
    private bool foldout;

    private void OnEnable()
    {
        pathManager = target as PathManager;
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if (GUILayout.Button("To Quadratic"))
        {
            for (int i = 0; i < pathManager.paths.Count; i++)
            {
                GenericBezierSpline s = pathManager.paths[i];
                if (s is CubicBezierSpline)
                {
                    pathManager.paths.Add(new QuadraticBezierSpline3D(s as CubicBezierSpline3D));
                    pathManager.paths.Last().UpdateMeshes(1);
                }
            }
        }

        {   /// Stored Paths
            EditorGUILayout.Space();
            foldout = EditorGUILayout.Foldout(foldout, "Paths (" + pathManager.paths.Count + ")", true);
            for (int i = 0; foldout && i < pathManager.paths.Count; i++)
            {
                GenericBezierSpline s = pathManager.paths[i];
                EditorGUI.indentLevel++;
                s.isActive = EditorGUILayout.Toggle("Path " + i.ToString(), s.isActive);
                EditorGUI.indentLevel--;
                GUI.enabled = s.isActive;
                EditorUtils.DoPathLayout(pathManager.paths[i]);
                EditorGUILayout.Space();
                GUI.enabled = true;
            }
        }
    }
}
#endif