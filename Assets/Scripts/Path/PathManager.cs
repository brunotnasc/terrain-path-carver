using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

[RequireComponent(typeof(PathEditor))]
public class PathManager : MonoBehaviour
{
    public KeyCode bakePathsKey = KeyCode.F2;
    public KeyCode createPathKey = KeyCode.F3;
    public KeyCode clearPathsKey = KeyCode.F5;
    public float smoothness = 0.5f;
    public float maxLateralInclination = 1f;
    public float inclinationMultiplier = 1f;
    public GeometricContinuity continuity = GeometricContinuity.G1;
    [Range(0.1f, 5.0f)] public float pointSize = 0.5f;
    [Range(0.1f, 50.0f)] public float sampleDistance = 1.0f;

    public List<GenericBezierSpline> paths = new List<GenericBezierSpline>();

    private PathEditor pathEditor;
    private PathBaker pathBaker;
    private ProceduralTerrain terrain;

    private void Start()
    {
        pathEditor = GetComponent<PathEditor>();
        pathBaker = GetComponent<PathBaker>();
        terrain = FindObjectOfType<ProceduralTerrain>();

        pathEditor.OnAction += HandleAction;
        pathEditor.OnPathCreated += (GenericBezierSpline p) => { if (p.vertexList.Count > 0) paths.Add(p); }; /// Add new path.
        pathEditor.OnPathEdited += (GenericBezierSpline p) => { if (p.vertexList.Count == 0) paths.Remove(p); }; /// Remove edited path with no vertices.
    }

    private void Update()
    {
        if (Input.GetKeyUp(createPathKey))
        {
            pathEditor.CreatePathCubic3D(smoothness, maxLateralInclination, inclinationMultiplier, continuity);
        }

        if (Input.GetKeyUp(bakePathsKey))
        {
            BakeAll();
        }

        if (Input.GetKeyUp(clearPathsKey))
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

    public void BakeAll()
    {
        List<GenericBezierSpline> current = new List<GenericBezierSpline>();
        if (pathEditor.currentPath != null) current.Add(pathEditor.currentPath);
        pathBaker.BakePaths(paths.Concat(current).Where(p => p is CubicBezierSpline3D && p.isActive && p.CurveCount > 0).ToList(), terrain);
    }

    private bool foldout = true;
    private bool pathsFoldout = true;

    public void DrawGUI()
    {
        pathEditor.DrawGUI();
        GUILayout.Space(5);
        pathBaker.DrawGUI();
        GUILayout.Space(5);

        foldout = GUIUtils.DoSectionTitle(foldout, "Path Manager");
        if (foldout)
        {
            GUIUtils.DoButton(
                new GUIContent(bakePathsKey.ToString() + ": Bake All Active Paths", "Converts all Bézier curves to quadratic and fills the Displacement Map."),
                null, BakeAll);
            GUIUtils.DoButton(
                new GUIContent("Reset Displacement", "Clears the Displacement Map."),
                null, pathBaker.ClearTexture);

            GUILayout.Space(5f);
            GUILayout.BeginHorizontal();
            pathsFoldout = GUIUtils.DoSectionTitle(pathsFoldout, "Paths | " + paths.Count, GUIUtils.SubsectionTitleStyle.MakeBold());
            GUIUtils.DoButton(
                new GUIContent(clearPathsKey.ToString() + ": Delete All", "Deletes all paths."),
                GUIUtils.WarnButtonStyle, paths.Clear, pathBaker.ClearTexture);
            GUILayout.EndHorizontal();

            if (pathsFoldout)
            {
                GUILayout.Space(5f);
                bool delete = false;
                for (int i = 0; i < paths.Count; i++)
                {
                    paths[i].DrawGUI("Path", i, () => delete = true);
                    if (delete)
                    {
                        paths.RemoveAt(i);
                        break;
                    }
                }
            }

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
        }
    }

    //private void OnValidate()
    //{
    //    if (Application.isPlaying)
    //    {
    //        foreach (GenericBezierSpline p in paths)
    //        {
    //            if (p is CubicBezierSpline)
    //            {
    //                p.UpdateSplineHandles(smoothness, continuity);
    //                p.UpdateSplineCurvatures(maxLateralInclination, inclinationMultiplier);
    //            }
    //            p.UpdateMeshes(pointSize, sampleDistance);
    //        }
    //        if (pathBaker != null)
    //        {
    //            pathBaker.BakePath(paths.Where(p => p is CubicBezierSpline && p.isActive).ToList(), terrain);
    //        }
    //    }
    //}

    private void HandleAction(GenericBezierSpline path, PathEditor.Mode mode, PathEditor.Action action)
    {
        //Debug.Log("Handle action!");
        BakeAll();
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
                    pathManager.paths.Last().UpdateMeshes(pathManager.pointSize, pathManager.sampleDistance);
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
                EditorGUI.BeginChangeCheck();
                EditorUtils.DoPathLayout(pathManager.paths[i]);
                s.GUIDirty |= EditorGUI.EndChangeCheck(); /// Forces the hex color string to be updated in the spline's GUI.
                EditorGUILayout.Space();
                GUI.enabled = true;
            }
        }
    }
}
#endif