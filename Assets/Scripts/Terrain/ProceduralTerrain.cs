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
/// Last update: Jun 28 2019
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

    [Header("GUI Config")]
    public bool showGUI;
    public KeyCode toggleGUIKey = KeyCode.F1;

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

        NodeMesh = MeshGenerator.GenGridMeshWithSkirt(nodeResolution);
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
    }

    private void Update()
    {
        if (Input.GetKeyUp(toggleGUIKey))
        {
            showGUI = !showGUI;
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

    private void OnValidate()
    {
        sizeWorld = Vector3.Max(sizeWorld, new Vector3(1, 0, 1));
        lodCount = Mathf.Max(lodCount, 1);
        heightmapResolution = Mathf.Max(heightmapResolution, 8);
        nodeResolution = Mathf.Max(nodeResolution, 8);
        //shadowLod = Mathf.Clamp(shadowLod, 0, lodCount - 1);

        if (Application.isPlaying)
        {
            if (Quadtree != null && Quadtree.IsInitialized)
            {
                Quadtree.Root.RecalculateNodeBounds();
                TerrainMaterial.SetVector("_TerrainSize", sizeWorld);
            }
        }
    }

    #region FPS
    float accTime = 0f;
    int accFrames = 0;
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
    }
    #endregion

    #region GUI
    private Material channelSelectorMaterial;
    private Vector4 texChannels = Vector4.one;

    private void OnGUI()
    {
        UpdateFPS();

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.normal.textColor = Color.green;
        style.fontSize += 18;
        GUI.Box(new Rect(900, 10, 150, 30), "FPS: " + fps, style);

        if (!showGUI) return;

        GUILayout.BeginArea(new Rect(10, 10, 400, 800));

        DoToggleButton("Toggle Heightmap Texture", ref HeightmapGenerator.debugTexture);
        if (HeightmapGenerator.debugTexture)
        {
            GUILayout.Box(Heightmap, GUILayout.Height(400));
        }
        DoToggleButton("Toggle Displacement Texture", ref PathBaker.debugTexture);
        if (PathBaker.debugTexture)
        {
            DoChannelSelector();
            channelSelectorMaterial.SetVector("_Channels", texChannels);
            GUILayout.Box("", GUILayout.Height(400)); /// Just to set the last rect
            Graphics.DrawTexture(GUILayoutUtility.GetLastRect(), DisplacementMap, channelSelectorMaterial);
        }

        DoToggleButton("Toggle Freeze Selection", ref Quadtree.freezeSelection);
        DoToggleButton("Toggle Debug Nodes", ref Quadtree.debugNodes);
        DoToggleButton("Toggle Debug Selected", ref Quadtree.debugSelected);
        DoToggleButton("Toggle Debug Frustum", ref Quadtree.debugFrustum);
        DoToggleButton("Toggle Debug LOD Distances", ref Quadtree.debugLODDistances);
        DoToggleButton("Toggle Debug Render Bounds", ref Renderer.debugRenderBounds);
        DoToggleButton("Toggle Debug Nodes Mesh", ref Renderer.debugNodesMesh);

        GUILayout.Space(10);
        GUILayout.Label("Selection Count: " + Quadtree.SelectionCount);
        GUILayout.Label("Nodes In Use: " + Quadtree.NodePool.NodesInUse);
        GUILayout.Space(5);
        //GUILayout.Label("Bezier Points: " + PathCreator.BezierCurvePoints.Count);
        //GUILayout.Label("Bezier LUT Size: " + PathCreator.BezierLUTPoints.Count);

        //GUILayout.Space(10);
        //if (GUILayout.Button((cameraFollow == null ? "Start" : "Stop") + " Camera Animation")) MakeCameraFollowPath();

        //GUILayout.Space(10);
        //if (GUILayout.Button("Save Path")) PathCreator.SavePath();
        //if (GUILayout.Button("Load Path")) PathCreator.LoadPath();
        //GUILayout.Space(10);
        if (GUILayout.Button("Export Maps")) ExportMaps();

        //if (GUILayout.Button("Rebake")) PathBaker.BakePath(PathManager.paths.Take(1).ToList(), this);
        //if (GUILayout.Button("Clear")) PathBaker.ClearTexture();

        GUILayout.EndArea();
    }

    private void ExportMaps()
    {
        ExportRenderTexture(Heightmap, "HeightmapClip.png", TextureFormat.RGBAFloat);
        ExportRenderTexture(DisplacementMap, "DisplacementClip.png", TextureFormat.RGBAFloat);
    }

    private void ExportRenderTexture(RenderTexture renderTex, string filename, TextureFormat format)
    {
        RenderTexture tmp = RenderTexture.active;

        RenderTexture.active = renderTex;

        Texture2D outTex = new Texture2D(renderTex.width, renderTex.height, format, false, true);
        outTex.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
        outTex.Apply();
        byte[] data = outTex.EncodeToPNG();
        System.IO.File.WriteAllBytes(@"D:\" + filename, data);

        RenderTexture.active = tmp;
    }

    private void DoToggleButton(string text, ref bool variable)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.normal.textColor = variable ? Color.red : style.normal.textColor;
        style.hover.textColor = style.normal.textColor;
        if (GUILayout.Button(text, style)) variable = !variable;
    }

    private void DoChannelSelector()
    {
        bool r = texChannels.x > 0, g = texChannels.y > 0, b = texChannels.z > 0, a = texChannels.w > 0;

        GUILayout.BeginHorizontal();
        DoToggleButton("Displacement", ref r);
        DoToggleButton("Distance", ref g);
        DoToggleButton("Height", ref b);
        DoToggleButton("Curvature", ref a);
        GUILayout.EndHorizontal();

        texChannels.x = r ? 1f : 0f;
        texChannels.y = g ? 1f : 0f;
        texChannels.z = b ? 1f : 0f;
        texChannels.w = a ? 1f : 0f;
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

    //public void SendBezierToGPU(Material material)
    //{
    //    material.SetInt("_BezierPointsCount", PathCreator.BezierCurvePoints.Count);

    //    if (PathCreator.BezierCurvePoints.Count < 4) return; /// Not one patch

    //    material.SetBuffer("_BezierPoints", PathCreator.BezierPointsBuffer);
    //    //material.SetInt("_BezierPointsCount", PathCreator.BezierPointsBuffer.count);

    //    material.SetBuffer("_BezierLUTPoints", PathCreator.BezierLUTBuffer);
    //    material.SetInt("_BezierLUTPointsCount", PathCreator.BezierLUTBuffer.count);

    //    material.SetBuffer("_BezierLUTHash", PathCreator.LUTHashBuffer);
    //    material.SetInt("_BezierLUTHashDim", PathCreator.hashDim);

    //    material.SetBuffer("_BezierLUTIndices", PathCreator.LUTIndicesBuffer);
    //    material.SetInt("_BezierLUTIndicesCount", PathCreator.LUTIndicesBuffer.count);

    //    material.SetInt("_PatchLUTSize", PathCreator.bezierPatchLUTSize);
    //    material.SetInt("_RefinementSteps", PathCreator.refinementSteps);

    //    //Vector2 minmax = new Vector2(PathCreator.BezierCurvePoints.Min(a => a.y), PathCreator.BezierCurvePoints.Max(a => a.y));
    //    //material.SetVector("_MinMaxPointsHeight", minmax);

    //    //Debug.Log("Material updated. " + PathCreator.refinementSteps);
    //}

    //public void SendBezierToGPU(ComputeShader compute, int kernel)
    //{
    //    compute.SetInt("_BezierPointsCount", PathCreator.BezierCurvePoints.Count);
    //    if (PathCreator.BezierCurvePoints.Count < 4) return; /// Not one patch

    //    compute.SetBuffer(kernel, "_BezierPoints", PathCreator.BezierPointsBuffer);
    //    //compute.SetInt("_BezierPointsCount", PathCreator.BezierPointsBuffer.count);

    //    compute.SetBuffer(kernel, "_BezierLUTPoints", PathCreator.BezierLUTBuffer);
    //    compute.SetInt("_BezierLUTPointsCount", PathCreator.BezierLUTBuffer.count);

    //    compute.SetBuffer(kernel, "_BezierLUTHash", PathCreator.LUTHashBuffer);
    //    compute.SetInt("_BezierLUTHashDim", PathCreator.hashDim);

    //    compute.SetBuffer(kernel, "_BezierLUTIndices", PathCreator.LUTIndicesBuffer);
    //    compute.SetInt("_BezierLUTIndicesCount", PathCreator.LUTIndicesBuffer.count);

    //    compute.SetInt("_PatchLUTSize", PathCreator.bezierPatchLUTSize);
    //    compute.SetInt("_RefinementSteps", PathCreator.refinementSteps);

    //    //Vector2 minmax = new Vector2(PathCreator.BezierCurvePoints.Min(a => a.y), PathCreator.BezierCurvePoints.Max(a => a.y));
    //    //compute.SetVector("_MinMaxPointsHeight", minmax);

    //    //Debug.Log("Compute updated. " + PathCreator.refinementSteps);
    //}
}

