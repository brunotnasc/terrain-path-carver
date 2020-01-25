using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

public class AppGUI : MonoBehaviour
{
    [Header("GUI Config")]
    public GUISkin skin;
    public KeyCode toggleGUIKey = KeyCode.F1;
    public bool guiFoldout = true;

    [Header("Textures")]
    public bool showHeightmapTexture = false;
    public bool showDisplacementMapTexture = false;
    private string mapExportPath; //@"C:" + System.IO.Path.DirectorySeparatorChar;

    [Header("Baking Parameters")]
    public bool isBakingEnabled = true;
    [Space]
    public Vector2Int hashDim = new Vector2Int(32, 32);
    public Vector2 carvingParams = new Vector2(5f, 10f);
    public Vector2 heightBlendParams = new Vector2(0.75f, 0.985f);
    public Vector3 inclinationParams = new Vector3(0.5f, 1f, 1f);
    public int iterations = 10;
    public float distanceBlendFactor = 0.1f; /// **
    public bool isQuadraticBezier = true;
    public bool useAnalyticalDistance = true;
    public bool useHeightBlending = true;
    public bool useInclination = true;
    public bool useSpatialHash = true;
    public bool useDistanceBlending = false; /// **
    public bool useAverageRoots = false; /// **

    [Header("Paths Manager")]
    public bool isPathsActive = true;
    [Space]
    public KeyCode createPathKey = KeyCode.F2;
    public KeyCode bakePathsKey = KeyCode.F3;
    public KeyCode resetDisplacementKey = KeyCode.F4;
    public KeyCode clearPathsKey = KeyCode.F5;
    public float smoothness = 0.6778f;
    public float maxLateralInclination = 1f;
    public float inclinationMultiplier = 10f;
    public GeometricContinuity continuity = GeometricContinuity.G2;
    [Range(0.1f, 5.0f)] public float pointSize = 0.5f;
    [Range(0.1f, 50.0f)] public float sampleDistance = 1.0f;
    private string pathsExportPath; //@"C:" + System.IO.Path.DirectorySeparatorChar;

    [Header("Path Editor")]
    public KeyCode pushVertexKey = KeyCode.LeftControl;
    public KeyCode popVertexKey = KeyCode.LeftShift;
    public KeyCode modifierKey = KeyCode.LeftAlt;
    public KeyCode completeActionKey = KeyCode.Space;
    public KeyCode abortActionKey = KeyCode.Escape;

    [Header("Benchmark")]
    public int measurementIterations = 10;

    /////////////////////////////////////////////////
    private ProceduralTerrain terrain;
    private PathManager pathManager;
    private PathEditor pathEditor;
    //private Material channelSelectorMaterial;
    private Vector4 texChannels = Vector4.one;
    private List<(string label, string description, Benchmarker.Results results)> benchmarkLog = new List<(string, string, Benchmarker.Results)>();

    private Vector2 pathManagerScroll = Vector2.zero;
    private Vector2 creationWindowscroll = Vector2.zero;
    private Vector2 resultsWindowscroll = Vector2.zero;

    private bool sectionMapsFoldout = true;
    private bool sectionRenderingFoldout = false;
    private bool sectionBakingFoldout = true;
    private bool sectionPathManagerFoldout = true;
    private bool subsectionPathsFoldout = true;
    private bool sectionBenchmarkFoldout = false;
    private bool subsectionResultsFoldout = false;
    private bool creationWindowfoldout = true;

    //////////////////////////////////////////////////

    private void Awake()
    {
        terrain = FindObjectOfType<ProceduralTerrain>();
        pathManager = FindObjectOfType<PathManager>();
        pathEditor = FindObjectOfType<PathEditor>();
        //channelSelectorMaterial = Resources.Load<Material>("ChannelSelectorMaterial");
        mapExportPath = "." + System.IO.Path.DirectorySeparatorChar; //Application.dataPath;
        pathsExportPath = "." + System.IO.Path.DirectorySeparatorChar; //Application.dataPath;
    }

    private void Update()
    {
        UpdateFPS();

        if (Input.GetKeyUp(toggleGUIKey))
        {
            guiFoldout = !guiFoldout;
        }

        if (Input.GetKeyUp(createPathKey))
        {
            pathManager.CreatePath();
        }

        if (Input.GetKeyUp(bakePathsKey))
        {
            pathManager.BakeAll();
        }

        if (Input.GetKeyUp(resetDisplacementKey))
        {
            pathManager.ResetDisplacement();
        }

        if (Input.GetKeyUp(clearPathsKey))
        {
            pathManager.DeleteAll();
        }
    }

    public PathBaker.BakeParams GetBakingParameters()
    {
        return new PathBaker.BakeParams
        {
            hashDim = hashDim,
            carvingParams = carvingParams,
            heightBlendParams = heightBlendParams,
            inclinationParams = inclinationParams,
            sizeWorld = terrain.sizeWorld,
            iterations = iterations,
            distanceBlendFactor = distanceBlendFactor,
            isQuadraticBezier = isQuadraticBezier,
            useAnalyticalDistance = useAnalyticalDistance,
            useHeightBlending = useHeightBlending,
            useInclination = useInclination,
            useSpatialHash = useSpatialHash,
            useDistanceBlending = useDistanceBlending,
            useAverageRoots = useAverageRoots
        };
    }

    #region FPS
    private int accFrames = 0;
    private float accTime = 0f;
    private float fps = 0f;

    private void UpdateFPS()
    {
        accTime += Time.deltaTime;
        accFrames++;

        if (accTime >= 1f)
        {
            accTime -= 1f;
            fps = accFrames;
            accFrames = 0;
        }
    }
    #endregion

    private void OnGUI()
    {
        GUI.skin = skin;
        GlobalFlags.CreateFlag(GlobalFlags.BakeFlag); /// Indicates if the paths need to be (re)baked (e.g., when a path is changed).
        GlobalFlags.CreateFlag(GlobalFlags.ReloadTerrainFlag);
        GlobalFlags.CreateFlag(GlobalFlags.ReloadTerrainMeshFlag);
        GlobalFlags.CreateFlag(GlobalFlags.ReloadHeightmapFlag);

        DoFPS();

        float layoutWidth = Mathf.Clamp(Screen.width * 0.3f, 500f, 600f);
        layoutWidth = Mathf.Min(layoutWidth, Screen.width * 0.45f);
        Rect boxRect = new Rect(10f, 10f, layoutWidth, guiFoldout ? Screen.height - 20f : 45f);
        Vector2 padding = new Vector2(10f, 10f);
        Rect menuRect = new Rect(boxRect.position + padding, boxRect.size - 2f * padding);
        GUI.Box(boxRect, Texture2D.blackTexture);

        GUILayout.BeginArea(menuRect);
        GUIUtils.DoToggleButton(toggleGUIKey.ToString() + ": Menu", ref guiFoldout);
        if (guiFoldout)
        {
            /// Maps
            GUILayout.Space(5);
            DoMaps(menuRect.size.x);

            /// Rendering
            GUILayout.Space(5);
            DoTerrainRendering();

            /// Baking
            GUILayout.Space(5);
            DoBaking();

            /// Path Manager
            GUILayout.Space(5);
            DoPathManager();

            /// Benchmark
            GUILayout.Space(5);
            DoBenchmark();

            if (!(sectionPathManagerFoldout && subsectionPathsFoldout) && !(sectionBenchmarkFoldout && subsectionResultsFoldout))
            {
                GUILayout.FlexibleSpace();
            }

            /// Tooltip
            GUILayout.Space(5);
            GUILayout.Box(GUI.tooltip, GUIUtils.TooltipBoxStyle);

        }
        GUILayout.EndArea();

        DoNewPathWindow(layoutWidth);

        GlobalFlags.CheckFlag(GlobalFlags.BakeFlag, pathManager.BakeAll);
    }

    private void DoFPS()
    {
        Rect fpsRect = new Rect(Screen.width - 160, 10, 150, 30);
        GUI.Box(fpsRect, "FPS: " + fps, GUIUtils.FPSDisplayStyle);
    }

    public void DoMaps(float layoutWidth)
    {
        sectionMapsFoldout = GUIUtils.DoSectionTitle(sectionMapsFoldout, "Maps");
        if (sectionMapsFoldout)
        {
            /// Texture Resolution
            bool guiChanged = GUI.changed;
            GUI.changed = false;
            GUIUtils.DoVectorField("Texture Resolution:", ref terrain.heightmapResolution);
            GUIUtils.CheckGUIChange(GlobalFlags.ReloadHeightmapFlag);
            GUI.changed = guiChanged;
            ValidateTextureResolution();
            GlobalFlags.CheckFlag(GlobalFlags.ReloadHeightmapFlag, terrain.ReloadHeightmap);

            GUILayoutOption textureHeight = GUILayout.Height(layoutWidth - 10f);

            /// Heightmap
            if (GUIUtils.DoToggleButton("Height Map", ref showHeightmapTexture))
            {
                GUILayout.Box(terrain.HeightmapTexture, textureHeight);
            }

            /// Displacement Map
            if (GUIUtils.DoToggleButton("Displacement Map", ref showDisplacementMapTexture))
            {
                GUIUtils.DoChannelSelector(new string[] { "Displacement", "Distance", "Height", "Curvature" }, ref texChannels);
                //channelSelectorMaterial.SetVector("_Channels", texChannels);

                //if((texChannels.x + texChannels.y + texChannels.z + texChannels.w) < 2f)
                //{
                //    channelSelectorMaterial.SetFloat("_MakeGrayscale", 1f);
                //}
                //else
                //{
                //    channelSelectorMaterial.SetFloat("_MakeGrayscale", 0f);
                //}

                //RenderTexture activeRenderTarget = RenderTexture.active;
                //RenderTexture tmp = RenderTexture.GetTemporary(terrain.DisplacementTexture.descriptor);
                //Graphics.SetRenderTarget(tmp);
                //Graphics.Blit(terrain.DisplacementTexture, channelSelectorMaterial);
                //RenderTexture.active = activeRenderTarget;

                RenderTexture tmp = TextureUtils.GetChannels(terrain.DisplacementTexture, texChannels, true);
                GUILayout.Box(tmp, textureHeight);
                RenderTexture.ReleaseTemporary(tmp);
            }

            /// Export
            GUILayout.BeginHorizontal();
            GUILayout.Label("Directory:");
            mapExportPath = GUILayout.TextField(mapExportPath);
            GUIUtils.DoButton(new GUIContent("Export Maps", "Exports the Heightmap and Displacement Map to JPG."), null, ExportMaps);
            GUILayout.EndHorizontal();
        }
    }

    private void DoTerrainRendering()
    {
        sectionRenderingFoldout = GUIUtils.DoSectionTitle(sectionRenderingFoldout, "Terrain Rendering");
        if (sectionRenderingFoldout)
        {
            /// Save GUI state
            bool guiChanged = GUI.changed;
            GUI.changed = false;

            //GUIUtils.DoVectorField("World Size:", ref terrain.sizeWorld);
            //GUIUtils.CheckGUIChange(GlobalFlags.ReloadTerrainFlag);

            GUIContent g0 = new GUIContent("Carving", "Enables real-time displacement using the Displacement Map.");
            GUIContent g1 = new GUIContent("Paths", "Enables rendering a basic texture along the paths.");
            GUIContent g2 = new GUIContent("Water", "Enables rendering a water mesh.");
            GUIContent g3 = new GUIContent("Skybox", "Enables the skybox.");
            GUIContent g4 = new GUIContent("Wireframe", "Shows the terrain mesh.");
            GUIContent g5 = new GUIContent("Contour Lines", "Shows contour lines on the terrain.");
            GUIContent g6 = new GUIContent("Flat Shading", "Sets flat shading mode.");
            GUIContent g7 = new GUIContent("Freeze Quadtree", "Stops updating the terrain quadtree.");

            GUIUtils.DoToggleButton(g0, ref terrain.enableCarving, terrain.SetCarving);
            GUIUtils.DoToggleButton(g1, ref terrain.renderPaths, terrain.SetRenderPaths);
            GUIUtils.DoToggleButton(g2, ref terrain.showWaterMesh, terrain.SetWaterMesh);
            GUIUtils.DoToggleButton(g3, ref terrain.showSkybox, terrain.SetSkybox);
            GUIUtils.DoToggleButton(g4, ref terrain.showWireframe, terrain.SetWireframe);
            GUIUtils.DoToggleButton(g5, ref terrain.showContourLines, terrain.SetContourLines);
            GUIUtils.DoToggleButton(g6, ref terrain.flatShading, terrain.SetFlatShading);
            GUIUtils.DoToggleButton(g7, ref terrain.Quadtree.freezeSelection);

            GUI.changed = false;
            //GUIUtils.DoIntField("LOD Count:", ref terrain.lodCount, GUIUtils.Slider(1, 8, 6));
            //GUIUtils.CheckGUIChange(GlobalFlags.ReloadTerrainFlag);
            GUIUtils.DoIntField("Node Mesh Resolution:", ref terrain.nodeLOD, GUIUtils.Slider(2, 10, 7));
            GUIUtils.CheckGUIChange(GlobalFlags.ReloadTerrainMeshFlag);
            //GUIUtils.DoIntField("Max Nodes To Render:", ref terrain.maxNodesToRender, GUIUtils.Slider(1, 1024, 128));
            //GUIUtils.CheckGUIChange(GlobalFlags.ReloadTerrainFlag);

            //GUILayout.Label("Quadtree Stats", GUIUtils.SubsectionTitleStyle);
            GUIUtils.DoHorizontalLabels(new string[] { "Quadtree Nodes: ", terrain.Quadtree.NodePool.NodesInUse.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Nodes Rendering: ", terrain.Quadtree.SelectionCount.ToString() });

            ValidateTerrainParameters();
            //GlobalFlags.CheckFlag(GlobalFlags.ReloadTerrainFlag, terrain.ReloadTerrain);
            GlobalFlags.CheckFlag(GlobalFlags.ReloadTerrainMeshFlag, terrain.ReloadMesh);

            /// Restore GUI state
            GUI.changed = guiChanged;
        }
    }

    private void DoBaking()
    {
        sectionBakingFoldout = GUIUtils.DoSectionTitle(sectionBakingFoldout, "Baking");
        if (sectionBakingFoldout)
        {
            /// Save GUI state
            bool guiChanged = GUI.changed;
            bool guiEnabled = GUI.enabled;
            GUI.changed = false;

            GUIContent c0 = new GUIContent("Baking", "Enables baking the paths on the Displacement Map.");
            GUIContent c1 = new GUIContent("Params:", "x: path width | y: smoothing distance"); /// Carving params
            GUIContent c2 = new GUIContent("Blend Height", "Averages the height of nearby paths to get a smoother transition.");
            GUIContent c3 = new GUIContent("Params:", "x: min | y: max | (xy values are realtive the carving distances)"); /// Height blending params
            GUIContent c4 = new GUIContent("Inclination", "Considers the path curvature when carving.");
            GUIContent c5 = new GUIContent("Params:", "x: min | y: max | z: attenuation | (xy values are realtive the carving distances)"); /// Inclination params
            GUIContent c6 = new GUIContent("Blend Distance", "Smoothly blends the minimum distances between nearby paths.");
            GUIContent c7 = new GUIContent("Factor:", "Factor used to blend the distances."); /// Distance blending factor
            GUIContent c8 = new GUIContent("Analytical", "Calculates the distance to the quadratic Bézier curve analytically, instead of iterating.");
            GUIContent c9 = new GUIContent("Iterations:", "Number of iterations used to calculate the approximate distance to the Bézier curve.");
            GUIContent c10 = new GUIContent("Hash", "Enables spatial hashing for improved performance when baking.");
            GUIContent c11 = new GUIContent("Dim:", "Number of hash cells in each dimension.");
            GUIContent c12 = new GUIContent("Convert To Quadratic Bezier", "Converts all cubic Bézier curves to quadratic before baking.");

            GUIStyle labelStyle = GUIUtils.AltValueFieldLabelStyle;
            GUIUtils.ValueFieldConfig config0 = new GUIUtils.ValueFieldConfig(true, true, true, true, 0.001f, 2f, 0.1f) { labelStyle = labelStyle };
            GUIUtils.ValueFieldConfig config1 = new GUIUtils.ValueFieldConfig(true, true, true, true, 1, 100, 10) { labelStyle = labelStyle };

            /// Carving Parameters
            GUIUtils.DoToggleButtonAndField(c0, ref isBakingEnabled, true, () => GUIUtils.DoVectorField(c1, ref carvingParams, labelStyle));
            GUI.enabled = isBakingEnabled;
            /// Height Blending
            GUIUtils.DoToggleButtonAndField(c2, ref useHeightBlending, true, () => GUIUtils.DoVectorField(c3, ref heightBlendParams, labelStyle));
            /// Inclinations
            GUIUtils.DoToggleButtonAndField(c4, ref useInclination, true, () => GUIUtils.DoVectorField(c5, ref inclinationParams, labelStyle));
            /// Spatial Hashing
            GUIUtils.DoToggleButtonAndField(c10, ref useSpatialHash, true, () => GUIUtils.DoVectorField(c11, ref hashDim, labelStyle));
            /// Distance Blending
            //GUIUtils.DoToggleButtonAndField(c6, ref useDistanceBlending, true, () => GUIUtils.DoFloatField(c7, ref distanceBlendFactor, config0));
            /// Is Quadratic Bezier
            GUIUtils.DoToggleButton(c12, ref isQuadraticBezier);
            /// Distance Calculation
            if (isQuadraticBezier)
            {
                GUIUtils.DoToggleButtonAndField(c8, ref useAnalyticalDistance, false, () => GUIUtils.DoIntField(c9, ref iterations, config1));
            }
            else /// When baking cubic, analytical distance calculation is not avaliable.
            {
                GUILayout.BeginHorizontal();
                bool tmp = GUI.enabled;
                GUI.enabled = false;
                bool alwaysFalse = false;
                GUIUtils.DoToggleButton(c8, ref alwaysFalse, null, GUILayout.Width(160));
                GUI.enabled = tmp;
                GUIUtils.DoIntField(c9, ref iterations, config1);
                GUILayout.EndHorizontal();
            }

            ValidateBakingParameters();
            GUIUtils.CheckGUIChange(GlobalFlags.BakeFlag);

            /// Restore GUI state
            GUI.changed = guiChanged;
            GUI.enabled = guiEnabled;

            long totalMemory = (PathHash.LastPivotTableSize * 2 * sizeof(int) + PathHash.LastHashTableSize * sizeof(int) + PathHash.LastControlPointsCount * 4 * sizeof(float));

            GUILayout.Space(5);
            GUILayout.Label("Last Created Hash Statistics", GUIUtils.SubsectionTitleStyle);
            GUIUtils.DoHorizontalLabels(new string[] { "Pivot Table Size: ", PathHash.LastPivotTableSize.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Hash Table Size: ", PathHash.LastHashTableSize.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Control Point Count: ", PathHash.LastControlPointsCount.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Total KiB: ", (totalMemory / 1024.0).ToString("F2") });
        }
    }

    public void DoPathManager()
    {
        sectionPathManagerFoldout = GUIUtils.DoSectionTitle(sectionPathManagerFoldout, "Path Manager");
        if (sectionPathManagerFoldout)
        {
            {
                bool guiEnabled = GUI.enabled; /// Save
                GUI.enabled = pathEditor.CurrentPath == null;
                GUIUtils.DoButton(createPathKey.ToString() + ": Create New Path", null, pathManager.CreatePath);
                GUI.enabled = guiEnabled; /// Restore
            }

            GUIUtils.DoButton(
                new GUIContent(bakePathsKey.ToString() + ": Bake All Active Paths", "Converts all Bézier curves to quadratic and fills the Displacement Map."),
                null, pathManager.BakeAll);
            GUIUtils.DoButton(
                new GUIContent(resetDisplacementKey.ToString() + ": Reset Displacement Map", "Clears the Displacement Map."),
                null, pathManager.ResetDisplacement);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Directory:");
            pathsExportPath = GUILayout.TextField(pathsExportPath);
            GUIUtils.DoButton(
                new GUIContent("Export Paths", "Save all paths to a JSON file (ignores the path being created, if there is one)."),
                null, () => pathManager.ExportPaths(pathsExportPath));

            GUIUtils.DoButton(
                new GUIContent("Load Paths", "Load paths from JSON file (deletes existing paths before loading)."),
                null, () => pathManager.LoadPaths(pathsExportPath));
            GUILayout.EndHorizontal();

            DoPaths();

            int pathCount = pathManager.Paths.Count;
            int curveCount = (pathManager.Paths.Sum(p => p.CurveCount) * (isQuadraticBezier ? 2 : 1));
            int ctrlPtsCount = curveCount * (isQuadraticBezier ? 2 : 3) + pathCount;
            GUIUtils.DoHorizontalLabels(new string[] { "Path Count: ", pathCount.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Curve Count: ", curveCount.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Control Point Count: ", ctrlPtsCount.ToString() });

        }
    }

    private void DoPaths()
    {
        GUILayout.Space(5f);
        GUILayout.BeginHorizontal();
        subsectionPathsFoldout = GUIUtils.DoSectionTitle(subsectionPathsFoldout, "Paths | " + pathManager.Paths.Count, GUIUtils.SubsectionTitleStyle.MakeBold());
        isPathsActive = GUIUtils.DoToggleButton(
            new GUIContent("Active", "Enables all paths (individual paths can still be inactive)."),
            ref isPathsActive);
        GUIUtils.DoButton(
            new GUIContent(clearPathsKey.ToString() + ": Delete All", "Deletes all paths."),
            GUIUtils.WarnButtonStyle, pathManager.DeleteAll);
        GUILayout.EndHorizontal();

        if (!isPathsActive)
        {
            bool guiEnabled = GUI.enabled; /// Save
            GUI.enabled = false;
            GUILayout.Space(5f);
            for (int i = 0; i < pathManager.Paths.Count; i++)
            {
                GUILayout.Label("Path | " + i + " | " + pathManager.Paths[i].GetType().ToString(), GUIUtils.SubsectionTitleStyle);
            }
            GUI.enabled = guiEnabled; /// Restore
        }
        else if (subsectionPathsFoldout)
        {
            pathManagerScroll = GUILayout.BeginScrollView(pathManagerScroll, false, true, GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.box);
            bool delete = false;
            for (int i = 0; i < pathManager.Paths.Count; i++)
            {
                pathManager.Paths[i].DrawGUI("Path", i, () => delete = true);
                if (delete)
                {
                    pathManager.Paths.RemoveAt(i);
                    break;
                }
            }
            GUILayout.EndScrollView();
        }
    }

    private void DoBenchmark()
    {
        sectionBenchmarkFoldout = GUIUtils.DoSectionTitle(sectionBenchmarkFoldout, "Benchmark");
        if (sectionBenchmarkFoldout)
        {
            GUIUtils.DoIntField(
                new GUIContent("Iterations:", "Number of times the measured task is executed."),
                ref measurementIterations, GUIUtils.Slider(1, 100, 10));
            GUIUtils.DoButton(
                new GUIContent("Measure Baking Time"), null, MeasureBaking);

            //GUILayout.Space(5f);
            //DoResults();
        }
    }

    private void DoResults()
    {
        GUILayout.BeginHorizontal();
        subsectionResultsFoldout = GUIUtils.DoSectionTitle(subsectionResultsFoldout, "Results", GUIUtils.SubsectionTitleStyle.MakeBold());
        GUIUtils.DoButton(new GUIContent("Clear Log", "Clears the results log."), GUIUtils.WarnButtonStyle, () => benchmarkLog.Clear());
        GUILayout.EndHorizontal();
        if (subsectionResultsFoldout)
        {
            resultsWindowscroll = GUILayout.BeginScrollView(resultsWindowscroll, false, true, GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.box);

            DoResultLine(
                    "Id",
                    "Task",
                    "Iter",
                    "Avg Time",
                    "Total Time",
                    "Description",
                    GUIUtils.BoldLabelStyle);

            GUILayout.Space(5f);
            for (int i = 0; i < benchmarkLog.Count; i++)
            {
                (string label, string description, Benchmarker.Results results) log = benchmarkLog[i];

                DoResultLine(
                    i.ToString(),
                    log.label,
                    log.results.iterations.ToString(),
                    log.results.averageMilliseconds.ToString("F3"),
                    log.results.totalMilliseconds.ToString("F3"),
                    log.description,
                    GUI.skin.label);
            }

            GUILayout.EndScrollView();
        }
    }

    private void DoResultLine(string id, string task, string iterations, string avgTime, string totalTime, string description, GUIStyle style)
    {
        GUILayout.BeginHorizontal();

        GUILayout.Label(id, style, GUILayout.Width(36));
        GUILayout.Label(task, style, GUILayout.Width(80));
        GUILayout.Label(iterations, style, GUILayout.Width(40));
        GUILayout.Label(avgTime, style, GUILayout.Width(120));
        GUILayout.Label(totalTime, style, GUILayout.Width(120));
        GUILayout.Label(description, style);

        GUILayout.EndHorizontal();
    }

    public void DoNewPathWindow(float layoutWidth)
    {
        if (pathEditor.CurrentMode != PathEditor.Mode.Create) return;

        float layoutHeight = creationWindowfoldout ? Mathf.Clamp(Screen.width * 0.5f, 300f, 500f) : 45f;
        layoutHeight = Mathf.Min(layoutHeight, Screen.height * 0.45f);
        Rect boxRect = new Rect(Screen.width - layoutWidth - 10, Screen.height - layoutHeight - 10, layoutWidth, layoutHeight);
        Vector2 padding = new Vector2(10f, 10f);
        Rect menuRect = new Rect(boxRect.position + padding, boxRect.size - 2f * padding);

        GUI.Box(boxRect, Texture2D.blackTexture);

        GUILayout.BeginArea(menuRect);
        creationWindowfoldout = GUIUtils.DoSectionTitle(creationWindowfoldout, "Creating Path");
        if (creationWindowfoldout)
        {
            GUILayout.Space(5f);
            GUIUtils.DoHorizontalLabels(new string[] { "Add Point:", pushVertexKey.ToString() + " + LeftClick" });
            GUIUtils.DoHorizontalLabels(new string[] { "Remove Point:", popVertexKey.ToString() + " + LeftClick" });
            GUILayout.Space(5f);

            GUIUtils.DoHorizontalLabels(new string[] { "Current Mode:", pathEditor.CurrentMode.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Current Action:", pathEditor.CurrentAction.ToString() });
            GUILayout.Space(5f);

            creationWindowscroll = GUILayout.BeginScrollView(creationWindowscroll, false, true, GUI.skin.horizontalScrollbar, GUI.skin.verticalScrollbar, GUI.skin.box);
            pathEditor.CurrentPath.DrawGUI("New Path", pathManager.Paths.Count, pathEditor.AbortAction);
            GUILayout.EndScrollView();
            GUILayout.Space(5f);
            GUILayout.FlexibleSpace();

            GUILayout.BeginHorizontal();
            GUIUtils.DoButton(completeActionKey.ToString() + ": Finalize", null, pathEditor.CompleteAction);
            GUIUtils.DoButton(abortActionKey.ToString() + ": Abort", GUIUtils.WarnButtonStyle, pathEditor.AbortAction);
            GUILayout.EndHorizontal();

            /// Tooltip
            GUILayout.Space(5);
            GUILayout.Box(GUI.tooltip, GUIUtils.TooltipBoxStyle);
        }
        GUILayout.EndArea();
    }

    private void MeasureBaking()
    {
        /// Get Paths
        bool Validate(GenericBezierSpline p) => p != null && p is CubicBezierSpline3D && p.isActive && p.CurveCount > 0;
        IEnumerable<GenericBezierSpline> toBake = pathManager.Paths.Where(p => Validate(p));

        /// Compile Arguments
        PathBaker.BakeArgs args = PathBaker.BakeArgs.CompileArgs(GetBakingParameters(), toBake, terrain);
        if (args == null)
        {
            Debug.LogWarning("Baking Measurement Failed.");
            return;
        }

        UnityEngine.Profiling.Profiler.BeginSample("Bake_Prepare");
        PathBaker.PrepareForDispatch(args, out int kernel, out int x, out int y);
        PathBaker.Dispatch(kernel, x, y); /// Cold run
        UnityEngine.Profiling.Profiler.EndSample();

        StartCoroutine(RunNextFrame(() => Benchmarker.Bake(measurementIterations, kernel, x, y)));

        //Benchmarker.Results results = Benchmarker.Bake(measurementIterations, args);
        //benchmarkLog.Add(("Bake", "Description", results));
    }

    private IEnumerator RunNextFrame(System.Action action)
    {
        yield return null;
        action.Invoke();
    }

    private void ValidateBakingParameters()
    {
        const float margin = 0.0001f;
        carvingParams.x = Mathf.Clamp(carvingParams.x, 0f, 50f);
        carvingParams.y = Mathf.Clamp(carvingParams.y, 0f, 100f);
        heightBlendParams.x = Mathf.Clamp(heightBlendParams.x, 0f, heightBlendParams.y - margin);
        heightBlendParams.y = Mathf.Clamp(heightBlendParams.y, heightBlendParams.x + margin, 1f);
        inclinationParams.x = Mathf.Clamp(inclinationParams.x, 0f, inclinationParams.y - margin);
        inclinationParams.y = Mathf.Clamp(inclinationParams.y, inclinationParams.x + margin, 1f);
        inclinationParams.z = Mathf.Clamp(inclinationParams.z, 1f, 50f);
        hashDim.x = Mathf.Clamp(hashDim.x, 1, 2048);
        hashDim.y = Mathf.Clamp(hashDim.y, 1, 2048);
    }

    private void ValidateTextureResolution()
    {
        terrain.heightmapResolution.x = Mathf.Clamp(/*Mathf.NextPowerOfTwo(*/terrain.heightmapResolution.x, 32, 4096);
        terrain.heightmapResolution.y = Mathf.Clamp(/*Mathf.NextPowerOfTwo(*/terrain.heightmapResolution.y, 32, 4096);
    }

    private void ValidateTerrainParameters()
    {
        //terrain.sizeWorld.x = Mathf.Clamp(terrain.sizeWorld.x, 10, 100000);
        //terrain.sizeWorld.y = Mathf.Clamp(terrain.sizeWorld.y, 10, 100000);
        //terrain.sizeWorld.z = Mathf.Clamp(terrain.sizeWorld.z, 10, 100000);

        //terrain.lodCount = Mathf.Clamp(Mathf.NextPowerOfTwo(terrain.lodCount), 1, 8);
        terrain.nodeLOD = Mathf.Clamp(terrain.nodeLOD, 2, 10);
        //terrain.maxNodesToRender = Mathf.Clamp(Mathf.NextPowerOfTwo(terrain.maxNodesToRender), 1, 1024);
    }

    private void ExportMaps()
    {
        /// Heightmap
        string heightmapPath = System.IO.Path.Combine(mapExportPath, "HeightMap_Export.png");
        TextureUtils.ExportRenderTexture(terrain.HeightmapTexture, heightmapPath, TextureFormat.RGBAFloat);

        /// Displacement Map
        string displacementMapPath = System.IO.Path.Combine(mapExportPath, "DisplacementMap_Export.png");
        RenderTexture tmpDisplacement = TextureUtils.GetChannels(terrain.DisplacementTexture, texChannels, true);
        TextureUtils.ExportRenderTexture(tmpDisplacement, displacementMapPath, TextureFormat.RGBAFloat);
        RenderTexture.ReleaseTemporary(tmpDisplacement);
    }
}
