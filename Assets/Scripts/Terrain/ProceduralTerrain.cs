using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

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

    public LODDistances LODDistances { get; private set; }
    public TerrainQuadtree Quadtree { get; private set; }
    public TerrainRenderer Renderer { get; private set; }
    public HeightmapGenerator HeightmapGenerator { get; private set; }
    public Mesh NodeMesh { get; private set; }
    public PathCreator PathCreator { get; private set; }

    //private Bounds boundsWorld;
    //private Texture2D heightmap;

    private void Awake()
    {
        LODDistances = GetComponent<LODDistances>();
        Quadtree = GetComponent<TerrainQuadtree>();
        Renderer = GetComponent<TerrainRenderer>();
        HeightmapGenerator = GetComponent<HeightmapGenerator>();
        PathCreator = FindObjectOfType<PathCreator>();

        HeightmapGenerator.textureResolution = heightmapResolution;
        NodeMesh = MeshGenerator.GenGridMeshWithSkirt(nodeResolution);
        LODDistances.Initialize(lodCount, nodeResolution, 2f, LODDistances.RangeType.Exponential); /// Initialize this before the Quadtree
        Quadtree.Initialize(this);
        Renderer.Initialize(this);

        HeightmapGenerator.OnTextureUpdated += () => Renderer.NodeMaterial.SetTexture("_HeightMap", HeightmapGenerator.HeightmapTexture);
    }

    private void Start()
    {
        Renderer.NodeMaterial.SetVector("_TerrainSize", sizeWorld);
    }

    private void Update()
    {
        if (Input.GetKeyUp(KeyCode.Space))
        {
            LODDistances.Initialize(lodCount, nodeResolution, 2f, LODDistances.RangeType.Exponential);
            Quadtree.Reset();
            Renderer.Reset();
            HeightmapGenerator.UpdateHeightmapTexture(heightmapResolution);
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
                Renderer.NodeMaterial.SetVector("_TerrainSize", sizeWorld);
            }
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 400, 800));

        GUILayout.Label("Selection Count: " + Quadtree.SelectionCount);
        GUILayout.Label("Nodes In Use: " + Quadtree.NodePool.NodesInUse);

        GUILayout.Space(10);

        DoToggleButton("Toggle Freeze Selection", ref Quadtree.freezeSelection);
        DoToggleButton("Toggle Debug Nodes", ref Quadtree.debugNodes);
        DoToggleButton("Toggle Debug Selected", ref Quadtree.debugSelected);
        DoToggleButton("Toggle Debug Frustum", ref Quadtree.debugFrustum);
        DoToggleButton("Toggle Debug LOD Distances", ref Quadtree.debugLODDistances);
        DoToggleButton("Toggle Debug Render Bounds", ref Renderer.debugRenderBounds);
        DoToggleButton("Toggle Debug Nodes Mesh", ref Renderer.debugNodesMesh);
        DoToggleButton("Toggle Heightmap Texture", ref HeightmapGenerator.debugTexture);

        if (HeightmapGenerator.debugTexture)
            GUILayout.Box(HeightmapGenerator.HeightmapTexture, GUILayout.Height(400));

        GUILayout.EndArea();
    }

    private void DoToggleButton(string text, ref bool variable)
    {
        GUIStyle style = new GUIStyle(GUI.skin.button);
        style.normal.textColor = variable ? Color.red : style.normal.textColor;
        style.hover.textColor = style.normal.textColor;
        if (GUILayout.Button(text, style)) variable = !variable;
    }
}
