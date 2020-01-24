using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

[RequireComponent(typeof(PathEditor))]
public class PathManager : MonoBehaviour
{
    public KeyCode createPathKey = KeyCode.F2;
    public KeyCode bakePathsKey = KeyCode.F3;
    public KeyCode resetDisplacementKey = KeyCode.F4;
    public KeyCode clearPathsKey = KeyCode.F5;
    public float smoothness = 0.5f;
    public float maxLateralInclination = 1f;
    public float inclinationMultiplier = 1f;
    public GeometricContinuity continuity = GeometricContinuity.G1;
    [Range(0.1f, 5.0f)] public float pointSize = 0.5f;
    [Range(0.1f, 50.0f)] public float sampleDistance = 1.0f;

    private string pathsExportPath = @"C:" + System.IO.Path.DirectorySeparatorChar;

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
            CreatePath();
        }

        if (Input.GetKeyUp(bakePathsKey))
        {
            BakeAll();
        }

        if (Input.GetKeyUp(resetDisplacementKey))
        {
            ResetDisplacement();
        }

        if (Input.GetKeyUp(clearPathsKey))
        {
            DeleteAll();
        }
    }

    private void OnRenderObject()
    {
        if (!pathsActive) return;

        foreach (GenericBezierSpline p in paths)
        {
            p.Render();
        }
    }

    public void CreatePath()
    {
        if (pathEditor.currentPath != null) return;
        pathEditor.CreatePathCubic3D(smoothness, maxLateralInclination, inclinationMultiplier, continuity);
    }

    public void BakeAll()
    {
        bool Validate(GenericBezierSpline p) => p != null && p is CubicBezierSpline3D && p.isActive && p.CurveCount > 0;

        IEnumerable<GenericBezierSpline> toBake = null;
        if (pathsActive)
            toBake = paths.Append(pathEditor.currentPath).Where(p => Validate(p));
        else if (Validate(pathEditor.currentPath))
            toBake = new[] { pathEditor.currentPath };

        pathBaker.BakePaths(toBake, terrain);
    }

    public void DeleteAll()
    {
        paths.Clear();
        if (pathEditor.currentPath != null) pathEditor.AbortAction();
        ResetDisplacement();
    }

    public void ResetDisplacement()
    {
        pathBaker.ClearTexture();
    }

    public void ExportPaths(string path)
    {
        if (paths.Count == 0) return;

        //List<GenericBezierSpline> current = new List<GenericBezierSpline>();
        //if (pathEditor.currentPath != null) current.Add(pathEditor.currentPath);
        List<GenericBezierSpline> toExport = paths/*.Concat(current)*/.Where(p => p is CubicBezierSpline3D && p.isActive && p.CurveCount > 0).ToList();

        SplineData[] data = toExport.Select(p => new SplineData(p)).ToArray();
        string json = FileUtils.SerializeToJSON(data, Newtonsoft.Json.TypeNameHandling.All, Newtonsoft.Json.Formatting.Indented);

        string filepath = System.IO.Path.Combine(path, "Paths_Export.json");
        FileUtils.WriteToFile(filepath, json);
    }

    public void LoadPaths(string path)
    {
        string filepath = System.IO.Path.Combine(path, "Paths_Export.json");
        SplineData[] data = FileUtils.LoadFromJSON<SplineData[]>(filepath, Newtonsoft.Json.TypeNameHandling.All, Newtonsoft.Json.Formatting.Indented);

        DeleteAll();

        foreach (SplineData d in data)
        {
            GenericBezierSpline p = GenericBezierSpline.CreateSpline(d);
            if (p is CubicBezierSpline3D) p.Bind(new QuadraticBezierSpline3D(0, 0, 0, GeometricContinuity.G0));
            p.UpdateMeshes();
            paths.Add(p);
        }

        BakeAll();
    }

    private bool foldout = true;
    private bool pathsFoldout = true;
    private bool pathsActive = true;

    public void DrawGUI()
    {
        foldout = GUIUtils.DoSectionTitle(foldout, "Path Manager");
        if (foldout)
        {
            {
                bool guiEnabled = GUI.enabled; /// Save
                GUI.enabled = pathEditor.currentPath == null;
                GUIUtils.DoButton(createPathKey.ToString() + ": Create New Path", null, CreatePath);
                GUI.enabled = guiEnabled; /// Restore
            }

            GUIUtils.DoButton(
                new GUIContent(bakePathsKey.ToString() + ": Bake All Active Paths", "Converts all Bézier curves to quadratic and fills the Displacement Map."),
                null, BakeAll);
            GUIUtils.DoButton(
                new GUIContent(resetDisplacementKey.ToString() + ": Reset Displacement Map", "Clears the Displacement Map."),
                null, ResetDisplacement);

            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Directory:");
                pathsExportPath = GUILayout.TextField(pathsExportPath);

                GUIUtils.DoButton(
                    new GUIContent("Export Paths", "Save all paths to a JSON file (ignores the path being created, if there is one)."),
                    null, () => ExportPaths(pathsExportPath));

                GUIUtils.DoButton(
                    new GUIContent("Load Paths", "Load paths from JSON file (deletes existing paths before loading)."),
                    null, () => LoadPaths(pathsExportPath));

                GUILayout.EndHorizontal();
            }

            DoPaths();
        }
    }

    private void DoPaths()
    {
        GUILayout.Space(5f);
        GUILayout.BeginHorizontal();
        pathsFoldout = GUIUtils.DoSectionTitle(pathsFoldout, "Paths | " + paths.Count, GUIUtils.SubsectionTitleStyle.MakeBold());

        pathsActive = GUIUtils.DoToggleButton(
            new GUIContent("Active", "Enables all paths (individual paths can still be inactive)."),
            ref pathsActive);

        GUIUtils.DoButton(
            new GUIContent(clearPathsKey.ToString() + ": Delete All", "Deletes all paths."),
            GUIUtils.WarnButtonStyle, DeleteAll);
        GUILayout.EndHorizontal();

        if (!pathsActive)
        {
            bool guiEnabled = GUI.enabled; /// Save
            GUI.enabled = false;
            GUILayout.Space(5f);
            for (int i = 0; i < paths.Count; i++)
            {
                GUILayout.Label("Path | " + i + " | " + paths[i].GetType().ToString(), GUIUtils.SubsectionTitleStyle);
            }
            GUI.enabled = guiEnabled; /// Restore
        }
        else if (pathsFoldout)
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
    }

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

        //if (GUILayout.Button("To Quadratic"))
        //{
        //    for (int i = 0; i < pathManager.paths.Count; i++)
        //    {
        //        GenericBezierSpline s = pathManager.paths[i];
        //        if (s is CubicBezierSpline)
        //        {
        //            pathManager.paths.Add(new QuadraticBezierSpline3D(s as CubicBezierSpline3D));
        //            pathManager.paths.Last().UpdateMeshes(pathManager.pointSize, pathManager.sampleDistance);
        //        }
        //    }
        //}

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