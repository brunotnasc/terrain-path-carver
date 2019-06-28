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
    public bool nodeSkirts = false;

    [Header("Renderer Config")]
    public int maxNodesToRender = 100;

    public LODDistances LODDistances { get; private set; }
    public TerrainQuadtree Quadtree { get; private set; }
    public TerrainRenderer Renderer { get; private set; }
    public HeightmapGenerator HeightmapGenerator { get; private set; }
    public Mesh NodeMesh { get; private set; }

    private Bounds boundsWorld;
    private Texture2D heightmap;

    private void Awake()
    {
        LODDistances = GetComponent<LODDistances>();
        Quadtree = GetComponent<TerrainQuadtree>();
        Renderer = GetComponent<TerrainRenderer>();
        HeightmapGenerator = GetComponent<HeightmapGenerator>();

        HeightmapGenerator.textureResolution = heightmapResolution;
        NodeMesh = MeshGenerator.GenGridMesh(nodeResolution);
        LODDistances.Initialize(lodCount, nodeResolution, 2f, LODDistances.RangeType.Exponential); /// Initialize this before the Quadtree
        Quadtree.Initialize(this);
        Renderer.Initialize(this);

        HeightmapGenerator.OnTextureUpdated += () => Renderer.NodeMaterial.SetTexture("_HeightMap", HeightmapGenerator.HeightmapTexture);

        Quadtree.DebugFrustum = false;
        Quadtree.DebugNodes = true;
        Quadtree.DebugSelected = false;
        Quadtree.DebugLODDistances = false;

        Renderer.DebugRenderBounds = true;
        Renderer.DebugNodes = false;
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
        }
    }

    private void OnDrawGizmos()
    {
        if (Application.isPlaying)
        {
            //LODDistances.DebugWithGizmos(transform.position);
            Quadtree.DebugWithGizmos();
        }
    }

    private void OnValidate()
    {
        sizeWorld = Vector3.Max(sizeWorld, new Vector3(1, 0, 1));
        lodCount = Mathf.Max(lodCount, 1);
        heightmapResolution = Mathf.Max(heightmapResolution, 8);
        nodeResolution = Mathf.Max(nodeResolution, 8);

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
        GUI.DrawTexture(new Rect(10, 10, 400, 400), HeightmapTexture);
    }
}
