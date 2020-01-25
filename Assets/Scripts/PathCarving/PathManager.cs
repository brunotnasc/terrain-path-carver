using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Utils;

[RequireComponent(typeof(PathEditor))]
public class PathManager : MonoBehaviour
{
    public List<GenericBezierSpline> Paths { get; private set; } = new List<GenericBezierSpline>();

    private ProceduralTerrain terrain;
    private PathEditor pathEditor;
    private AppGUI appGUI;

    private void Awake()
    {
        terrain = FindObjectOfType<ProceduralTerrain>();
        pathEditor = FindObjectOfType<PathEditor>();
        appGUI = FindObjectOfType<AppGUI>();

        pathEditor.OnAction += HandleAction;
        pathEditor.OnPathCreated += (GenericBezierSpline p) => { if (p.vertexList.Count > 0) Paths.Add(p); }; /// Add new path.
        pathEditor.OnPathEdited += (GenericBezierSpline p) => { if (p.vertexList.Count == 0) Paths.Remove(p); }; /// Remove edited path with no vertices.
    }

    private void OnRenderObject()
    {
        if (!appGUI.isPathsActive) return;

        foreach (GenericBezierSpline p in Paths)
        {
            p.Render();
        }
    }

    public void CreatePath()
    {
        if (pathEditor.CurrentPath != null) return;
        pathEditor.CreatePathCubic3D(appGUI.smoothness, appGUI.maxLateralInclination, appGUI.inclinationMultiplier, appGUI.continuity);
    }

    public void BakeAll()
    {
        if (!appGUI.isBakingEnabled) return;

        /// Get Paths
        bool Validate(GenericBezierSpline p) => p != null && p is CubicBezierSpline3D && p.isActive && p.CurveCount > 0;
        IEnumerable<GenericBezierSpline> toBake = null;
        if (appGUI.isPathsActive)
        {
            toBake = Paths.Append(pathEditor.CurrentPath).Where(p => Validate(p));
        }
        else if (Validate(pathEditor.CurrentPath))
        {
            toBake = new[] { pathEditor.CurrentPath };
        }

        /// Compile Arguments
        PathBaker.BakeArgs args = PathBaker.BakeArgs.CompileArgs(appGUI.GetBakingParameters(), toBake, terrain);
        if (args == null)
        {
            ResetDisplacement();
            return;
        }

        /// Bake
        PathBaker.Bake(args, true);
    }

    public void DeleteAll()
    {
        Paths.Clear();
        if (pathEditor.CurrentPath != null) pathEditor.AbortAction();
        ResetDisplacement();
    }

    public void ResetDisplacement()
    {
        PathBaker.ClearBake(terrain.DisplacementTexture);
    }

    public void ExportPaths(string path)
    {
        if (Paths.Count == 0) return;

        //List<GenericBezierSpline> current = new List<GenericBezierSpline>();
        //if (pathEditor.currentPath != null) current.Add(pathEditor.currentPath);
        List<GenericBezierSpline> toExport = Paths/*.Concat(current)*/.Where(p => p is CubicBezierSpline3D && p.isActive && p.CurveCount > 0).ToList();

        SplineData[] data = toExport.Select(p => new SplineData(p)).ToArray();
        string json = JSONUtils.Serialize(data, Newtonsoft.Json.TypeNameHandling.All, Newtonsoft.Json.Formatting.Indented);
        string filepath = System.IO.Path.Combine(path, "Paths_Export.json");
        FileUtils.WriteToFile(filepath, json);
    }

    public void LoadPaths(string path)
    {
        string filepath = System.IO.Path.Combine(path, "Paths_Export.json");
        string json = FileUtils.ReadToEnd(filepath);
        SplineData[] data = JSONUtils.Deserialize<SplineData[]>(json, Newtonsoft.Json.TypeNameHandling.All, Newtonsoft.Json.Formatting.Indented);

        DeleteAll();

        foreach (SplineData d in data)
        {
            GenericBezierSpline p = GenericBezierSpline.CreateSpline(d);
            if (p is CubicBezierSpline3D) p.Bind(new QuadraticBezierSpline3D(0, 0, 0, GeometricContinuity.G0));
            p.UpdateMeshes();
            Paths.Add(p);
        }

        BakeAll();
    }

    private void HandleAction(GenericBezierSpline path, PathEditor.Mode mode, PathEditor.Action action)
    {
        BakeAll();
    }
}