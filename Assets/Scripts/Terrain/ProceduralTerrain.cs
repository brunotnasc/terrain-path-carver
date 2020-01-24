using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Mathematics;
using UnityEngine;
using Utils;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Jan 07 2020
/// ************************************************** ///

public class ProceduralTerrain : MonoBehaviour
{
    [Header("Terrain Config")]
    public Vector3 sizeWorld = new Vector3(1024, 100, 1024);
    public int lodCount = 4;

    [Header("Heightmap Config")]
    public int heightmapResolution = 1024;

    [Header("Quadtree Config")]
    public int nodeResolution = 128;
    //public bool nodeSkirts = false;

    [Header("Renderer Config")]
    public int maxNodesToRender = 100;
    //public int shadowLod = 3;
    public bool enableCarving = true;
    public bool renderPaths = true;
    public bool showSkybox = true;
    public bool showWireframe = false;
    public bool showWaterMesh = false;
    public bool showContourLines = false;
    public bool flatShading = false;
    public GameObject waterMesh;

    [Header("GUI Config")]
    public bool foldout = true;
    public KeyCode toggleGUIKey = KeyCode.F1;
    public GUISkin skin;

    //[Header("Camera Animation")]
    //public Vector3 cameraOffset;
    //public float unitsPerSec = 2f;

    public LODDistances LODDistances { get; private set; }
    public TerrainQuadtree Quadtree { get; private set; }
    public TerrainRenderer Renderer { get; private set; }
    public HeightmapGenerator HeightmapGenerator { get; private set; }
    public Mesh NodeMesh { get; private set; }
    public PathManager PathManager { get; private set; }
    public PathEditor PathEditor { get; private set; }
    public PathBaker PathBaker { get; private set; }

    public RenderTexture Heightmap { get => HeightmapGenerator.HeightmapTexture; }
    public RenderTexture DisplacementMap { get => PathBaker.DisplacementTexture; }
    public Material TerrainMaterial { get => Renderer.NodeMaterial; }

    private void Awake()
    {
        LODDistances = GetComponent<LODDistances>();
        Quadtree = GetComponent<TerrainQuadtree>();
        Renderer = GetComponent<TerrainRenderer>();
        HeightmapGenerator = GetComponent<HeightmapGenerator>();
        PathManager = FindObjectOfType<PathManager>();
        PathEditor = FindObjectOfType<PathEditor>();
        PathBaker = FindObjectOfType<PathBaker>();

        NodeMesh = Utils.MeshGenerator.GenGridMeshWithSkirt(nodeResolution);
        /// Initialize the LODDistances before the Quadtree
        LODDistances.Initialize(lodCount, nodeResolution, 2f, LODDistances.RangeType.Exponential);
        Quadtree.Initialize(this);
        Renderer.Initialize(this);

        HeightmapGenerator.OnTextureCreated += (res) => Renderer.NodeMaterial.SetTexture("_HeightMap", Heightmap);
        HeightmapGenerator.Initialize(heightmapResolution);
        HeightmapGenerator.OnTextureCreated += (res) => PathBaker.CreateTexture(res);
        //HeightmapGenerator.OnHeighmapGenerated += () => PathBaker.BakePath(PathManager.paths, this);

        PathBaker.OnTextureCreated += (res) => Renderer.NodeMaterial.SetTexture("_DisplacementMap", DisplacementMap);
        PathBaker.Initialize(heightmapResolution);

        //PathEditor.OnPathCreated += (p) => PathBaker.ClearTexture(DisplacementMap);
        //PathEditor.OnPathCreated += (p) => PathBaker.BakePath(new GenericBezierSpline[] { p }, this);

        /// GUI
        channelSelectorMaterial = Resources.Load<Material>("ChannelSelectorMaterial");
    }

    private void Start()
    {
        Renderer.NodeMaterial.SetVector("_TerrainSize", sizeWorld);
        Renderer.NodeMaterial.SetTexture("_DisplacementMap", DisplacementMap);
        Renderer.NodeMaterial.SetTexture("_HeightMap", Heightmap);
        SetWireframe();
        SetContourLines();
        SetFlatShading();
        SetCarving();
        SetRenderPaths();
        SetSkybox();
        SetWaterMesh();
    }

    private void Update()
    {
        if (Input.GetKeyUp(toggleGUIKey))
        {
            foldout = !foldout;
        }

        //if (Input.GetKeyUp(KeyCode.Space))
        //{
        //    bool carve = !(TerrainMaterial.GetFloat("_CarvingEnabled") > 0);
        //    TerrainMaterial.SetFloat("_CarvingEnabled", carve ? 1 : 0);
        //}

        if (Input.GetKeyUp(KeyCode.F8))
        {
            LODDistances.Initialize(lodCount, nodeResolution, 2f, LODDistances.RangeType.Exponential);
            Quadtree.Reset();
            Renderer.Reset();
            HeightmapGenerator.CreateTexture(heightmapResolution);
        }
    }

    private void OnDrawGizmos()
    {
        if (Application.isPlaying)
        {
            Quadtree.DebugWithGizmos();
            Renderer.DebugWithGizmos();
        }
    }

    //private void OnValidate()
    //{
    //    sizeWorld = Vector3.Max(sizeWorld, new Vector3(1, 0, 1));
    //    lodCount = Mathf.Max(lodCount, 1);
    //    heightmapResolution = Mathf.Max(heightmapResolution, 8);
    //    nodeResolution = Mathf.Max(nodeResolution, 8);
    //    //shadowLod = Mathf.Clamp(shadowLod, 0, lodCount - 1);

    //    if (Application.isPlaying)
    //    {
    //        if (Quadtree != null && Quadtree.IsInitialized)
    //        {
    //            Quadtree.Root.RecalculateNodeBounds();
    //            TerrainMaterial.SetVector("_TerrainSize", sizeWorld);
    //        }
    //    }
    //}

    #region FPS
    int accFrames = 0;
    float accTime = 0f;
    float fps = 0;

    private void UpdateFPS()
    {
        accTime += Time.deltaTime;
        accFrames++;

        if (accTime >= 1f)
        {
            accTime -= 1;
            fps = accFrames;
            accFrames = 0;
        }

        Rect fpsRect = new Rect(Screen.width - 160, 10, 150, 30);
        GUI.Box(fpsRect, "FPS: " + fps, GUIUtils.FPSDisplayStyle);
    }
    #endregion

    #region GUI
    private Material channelSelectorMaterial;
    private Vector4 texChannels = Vector4.one;
    private Vector2 scroll = Vector2.zero;
    private string mapsExportPath = @"C:" + System.IO.Path.DirectorySeparatorChar;
    private bool mapsSection = true;
    private bool terrainRenderingFoldout = false;

    private void OnGUI()
    {
        GUI.skin = skin;
        GlobalFlags.CreateFlag(GlobalFlags.BakeFlag); /// Indicates if the paths need to be (re)baked (e.g., when a path is changed).

        UpdateFPS();

        float layoutWidth = Mathf.Clamp(Screen.width * 0.3f, 500f, 600f);
        layoutWidth = Mathf.Min(layoutWidth, Screen.width * 0.45f);
        Rect boxRect = new Rect(10f, 10f, layoutWidth, foldout ? Screen.height - 20f : 45f);
        Vector2 padding = new Vector2(10f, 10f);
        Rect menuRect = new Rect(boxRect.position + padding, boxRect.size - 2f * padding);
        GUI.Box(boxRect, Texture2D.blackTexture);

        GUILayout.BeginArea(menuRect);
        GUIUtils.DoToggleButton(toggleGUIKey.ToString() + ": Menu", ref foldout);
        if (foldout)
        {
            /// Maps
            DoMaps(menuRect);

            /// Rendering
            GUILayout.Space(5);
            DoTerrainRendering();

            /// Baking
            GUILayout.Space(5);
            PathBaker.DrawGUI();

            /// Path Manager
            GUILayout.Space(5);
            scroll = GUILayout.BeginScrollView(scroll, false, true);
            PathManager.DrawGUI();
            GUILayout.EndScrollView();

            /// Benchmark
            GUILayout.Space(5);

            Benchmarker.Task[] tasks = new[]
            {
                new Benchmarker.Task(new GUIContent(), PathBaker)
            };

            Benchmarker.DrawGUI();

            /// Tooltip
            GUILayout.Space(5);
            GUILayout.Box(GUI.tooltip, GUIUtils.TooltipBoxStyle);

        }
        GUILayout.EndArea();

        PathEditor.DrawGUI(layoutWidth, PathManager.paths.Count);

        GlobalFlags.CheckFlag(GlobalFlags.BakeFlag, PathManager.BakeAll);
    }

    private void DoMaps(Rect rect)
    {
        GUILayout.Space(5);
        mapsSection = GUIUtils.DoSectionTitle(mapsSection, "Maps");
        if (mapsSection)
        {
            GUIUtils.DoToggleButton("Height Map", ref HeightmapGenerator.debugTexture);
            GUILayoutOption textureHeight = GUILayout.Height(rect.size.x - 10);
            if (HeightmapGenerator.debugTexture)
            {
                GUILayout.Box(Heightmap, textureHeight);
            }
            GUIUtils.DoToggleButton("Displacement Map", ref PathBaker.debugTexture);
            if (PathBaker.debugTexture)
            {
                GUIUtils.DoChannelSelector(new string[] { "Displacement", "Distance", "Height", "Curvature" }, ref texChannels);
                channelSelectorMaterial.SetVector("_Channels", texChannels);
                RenderTexture activeRenderTarget = RenderTexture.active;
                RenderTexture tmp = RenderTexture.GetTemporary(DisplacementMap.descriptor);
                Graphics.SetRenderTarget(tmp);
                Graphics.Blit(DisplacementMap, channelSelectorMaterial);
                RenderTexture.active = activeRenderTarget;
                GUILayout.Box(tmp, textureHeight);
                RenderTexture.ReleaseTemporary(tmp);
            }
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Directory:");
                mapsExportPath = GUILayout.TextField(mapsExportPath);
                if (GUILayout.Button("Export Maps")) ExportMaps(mapsExportPath);
                GUILayout.EndHorizontal();
            }
        }
    }

    private void DoTerrainRendering()
    {
        terrainRenderingFoldout = GUIUtils.DoSectionTitle(terrainRenderingFoldout, "Terrain Rendering");
        if (terrainRenderingFoldout)
        {
            GUIUtils.DoToggleButton(new GUIContent("Carving", "Enables real-time displacement using the Displacement Map."), ref enableCarving, SetCarving);
            GUIUtils.DoToggleButton(new GUIContent("Paths", "Enables rendering a basic texture along the paths."), ref renderPaths, SetRenderPaths);
            GUIUtils.DoToggleButton(new GUIContent("Water", "Enables rendering a water mesh."), ref showWaterMesh, SetWaterMesh);
            GUIUtils.DoToggleButton(new GUIContent("Skybox", "Enables the skybox."), ref showSkybox, SetSkybox);
            GUIUtils.DoToggleButton(new GUIContent("Wireframe", "Shows the terrain mesh."), ref showWireframe, SetWireframe);
            GUIUtils.DoToggleButton(new GUIContent("Contour Lines", "Shows contour lines on the terrain."), ref showContourLines, SetContourLines);
            GUIUtils.DoToggleButton(new GUIContent("Flat Shading", "Sets flat shading mode."), ref flatShading, SetFlatShading);
            GUIUtils.DoToggleButton(new GUIContent("Freeze Quadtree", "Stops updating the terrain quadtree."), ref Quadtree.freezeSelection);

            //GUILayout.Label("Quadtree Stats", GUIUtils.SubsectionTitleStyle);
            GUIUtils.DoHorizontalLabels(new string[] { "Quadtree Nodes: ", Quadtree.NodePool.NodesInUse.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Nodes Rendering: ", Quadtree.SelectionCount.ToString() });
        }
        //GUIUtils.DoToggleButton("Toggle Debug Nodes", ref Quadtree.debugNodes);
        //GUIUtils.DoToggleButton("Toggle Debug Selected", ref Quadtree.debugSelected);
        //GUIUtils.DoToggleButton("Toggle Debug Frustum", ref Quadtree.debugFrustum);
        //GUIUtils.DoToggleButton("Toggle Debug LOD Distances", ref Quadtree.debugLODDistances);
        //GUIUtils.DoToggleButton("Toggle Debug Render Bounds", ref Renderer.debugRenderBounds);
        //GUIUtils.DoToggleButton("Toggle Debug Nodes Mesh", ref Renderer.debugNodesMesh);
        //if (GUILayout.Button((cameraFollow == null ? "Start" : "Stop") + " Camera Animation")) MakeCameraFollowPath();
        //if (GUILayout.Button("Save Path")) PathCreator.SavePath();
        //if (GUILayout.Button("Load Path")) PathCreator.LoadPath();
    }

    private void ExportMaps(string path)
    {
        TextureUtils.ExportRenderTexture(Heightmap, path + "HeightMap_Export.png", TextureFormat.RGBAFloat);
        TextureUtils.ExportRenderTexture(DisplacementMap, path + "DisplacementMap_Export.png", TextureFormat.RGBAFloat);
    }

    private void SetWireframe()
    {
        if (showWireframe) TerrainMaterial.EnableKeyword("_WIREFRAME_SMOOTH");
        else TerrainMaterial.DisableKeyword("_WIREFRAME_SMOOTH");
    }

    private void SetContourLines()
    {
        if (showContourLines) TerrainMaterial.EnableKeyword("_CONTOUR_1_10_100_1000");
        else TerrainMaterial.DisableKeyword("_CONTOUR_1_10_100_1000");
    }

    private void SetFlatShading()
    {
        if (flatShading)
        {
            TerrainMaterial.DisableKeyword("_NORMAL_PER_FRAGMENT");
            TerrainMaterial.EnableKeyword("_FLAT_SHADING");
        }
        else
        {
            TerrainMaterial.DisableKeyword("_FLAT_SHADING");
            TerrainMaterial.EnableKeyword("_NORMAL_PER_FRAGMENT");
        }
    }

    private void SetCarving()
    {
        TerrainMaterial.SetFloat("_CarvingEnabled", enableCarving ? 1f : 0f);
    }

    private void SetRenderPaths()
    {
        TerrainMaterial.SetFloat("_RenderRoads", renderPaths ? 1f : 0f);
    }

    private void SetSkybox()
    {
        Camera.main.clearFlags = showSkybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
    }

    private void SetWaterMesh()
    {
        waterMesh.SetActive(showWaterMesh);
    }

    #endregion

    //Coroutine cameraFollow;
    //void MakeCameraFollowPath()
    //{
    //    if (cameraFollow != null)
    //    {
    //        StopCoroutine(cameraFollow);
    //        cameraFollow = null;
    //    }
    //    else
    //    {
    //        cameraFollow = StartCoroutine(FollowPathRoutine());
    //    }
    //}

    //IEnumerator FollowPathRoutine()
    //{
    //    Transform cam = Camera.main.transform;
    //    List<Vector3> pts = PathCreator.BezierCurvePoints;
    //    //Vector3 prev = pts[0];
    //    for (int i = 0; i < (pts.Count - 1); i += 3)
    //    {
    //        float t = 0;
    //        while (t < 1)
    //        {
    //            Vector3 p1 = PathManager.EvaluateBezierPoint(pts[i], pts[i + 1], pts[i + 2], pts[i + 3], t);

    //            int j = i;
    //            float t2 = t + 0.05f;
    //            Vector3 p2;
    //            if (t2 > 1 && (j + 3) < (pts.Count - 1))
    //            {
    //                t2 -= 1;
    //                j += 3;
    //            }

    //            p2 = PathManager.EvaluateBezierPoint(pts[j], pts[j + 1], pts[j + 2], pts[j + 3], t2);

    //            Vector3 dir = p2 - p1;
    //            cam.SetPositionAndRotation(p1 + cameraOffset, Quaternion.LookRotation(dir, Vector3.up));

    //            //float distance = Vector3.Distance(prev, p1);
    //            //prev = p1;
    //            //float modifier = Mathf.Clamp((unitsPerSec * Time.deltaTime) / (distance + Mathf.Epsilon), 0.01f, 2f);

    //            t += (Time.deltaTime / unitsPerSec);// * modifier;
    //            yield return null;
    //        }
    //    }

    //    cameraFollow = null;
    //}
}

