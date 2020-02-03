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

[RequireComponent(typeof(LODDistances), typeof(TerrainQuadtree), typeof(TerrainRenderer))]
public class ProceduralTerrain : MonoBehaviour
{
    [Header("Terrain Config")]
    public Vector3 sizeWorld = new Vector3(1024, 100, 1024);
    public int quadtreeLODCount = 4;

    [Header("Heightmap Config")]
    public Vector2Int heightmapResolution = new Vector2Int(1024, 1024);
    public NoiseSettings terrainNoise;

    [Header("Quadtree Config")]
    public int nodeLOD = 7;
    public int NodeResolution => Mathf.RoundToInt(Mathf.Pow(2f, nodeLOD));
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

    public LODDistances LODDistances { get; private set; }
    public TerrainQuadtree Quadtree { get; private set; }
    public TerrainRenderer Renderer { get; private set; }
    public Mesh NodeMesh { get; private set; }
    public PathManager PathManager { get; private set; }
    public PathEditor PathEditor { get; private set; }

    public RenderTexture HeightmapTexture { get; private set; }
    public RenderTexture DisplacementTexture { get; private set; }
    public Material TerrainMaterial { get => Renderer.NodeMaterial; }

    public System.Action OnTexturesCreated { get; set; }

    private void Awake()
    {
        LODDistances = GetComponent<LODDistances>();
        Quadtree = GetComponent<TerrainQuadtree>();
        Renderer = GetComponent<TerrainRenderer>();

        PathManager = FindObjectOfType<PathManager>();
        PathEditor = FindObjectOfType<PathEditor>();

        ReloadMesh();  //NodeMesh = Utils.MeshGenerator.GenGridMeshWithSkirt(nodeResolution);
        LODDistances.Initialize(quadtreeLODCount, NodeResolution, 2f, LODDistances.RangeType.Exponential); /// Initialize the LODDistances before the Quadtree
        Quadtree.Initialize(this);
        Renderer.Initialize(this);
        PathBaker.Initialize();
        HeightmapGenerator.Initialize();
        HeightmapGenerator.OnHeighmapGenerated += PathManager.BakeAll;
        OnTexturesCreated += () => PathBaker.ClearBake(DisplacementTexture);
        OnTexturesCreated += () => HeightmapGenerator.GenerateHeightmap(HeightmapTexture, terrainNoise);
        terrainNoise.OnValuesUpdated += () => HeightmapGenerator.GenerateHeightmap(HeightmapTexture, terrainNoise);
        CreateTextures();
    }

    private void Start()
    {
        SetTerrainSize();
        SetTextures();
        SetWireframe();
        SetContourLines();
        SetFlatShading();
        SetCarving();
        SetRenderPaths();
        SetSkybox();
        SetWaterMesh();
    }

    //public void ReloadTerrain()
    //{
    //    ReloadMesh();
    //    LODDistances.Initialize(quadtreeLODCount, NodeResolution, 2f, LODDistances.RangeType.Exponential);
    //    Quadtree.Reset();
    //    Renderer.Reset();
    //    SetTerrainSize();
    //    SetTextures();
    //    Debug.Log("Reload tearrain");
    //}

    public void ReloadMesh()
    {
        NodeMesh = Utils.MeshGenerator.GenGridMeshWithSkirt(NodeResolution);
        //Debug.Log("Reload mesh");
    }

    public void ReloadHeightmap()
    {
        CreateTextures();
        SetTextures();
        //Debug.Log("Reload heightmap");
    }

    private void CreateTextures()
    {
        if (HeightmapTexture != null) HeightmapTexture.Release();
        HeightmapTexture = TextureUtils.CreateRenderTexture(heightmapResolution.x, heightmapResolution.y, RenderTextureFormat.ARGBFloat);

        if (DisplacementTexture != null) DisplacementTexture.Release();
        DisplacementTexture = TextureUtils.CreateRenderTexture(heightmapResolution.x, heightmapResolution.y, RenderTextureFormat.ARGBFloat);

        OnTexturesCreated?.Invoke();
        //Debug.Log("Create Textures");
    }

    private void OnDrawGizmos()
    {
        if (Application.isPlaying)
        {
            Quadtree.DebugWithGizmos();
            Renderer.DebugWithGizmos();
        }
    }

    private void OnApplicationQuit()
    {
        if (HeightmapTexture != null) HeightmapTexture.Release();
        if (DisplacementTexture != null) DisplacementTexture.Release();
        PathBaker.Release();
    }

    #region RENDERING
    public void SetTextures()
    {
        Renderer.NodeMaterial.SetTexture("_HeightMap", HeightmapTexture);
        Renderer.NodeMaterial.SetTexture("_DisplacementMap", DisplacementTexture);
    }

    public void SetTerrainSize()
    {
        Renderer.NodeMaterial.SetVector("_TerrainSize", sizeWorld);
    }

    public void SetWireframe()
    {
        if (showWireframe) TerrainMaterial.EnableKeyword("_WIREFRAME_SMOOTH");
        else TerrainMaterial.DisableKeyword("_WIREFRAME_SMOOTH");
    }

    public void SetContourLines()
    {
        if (showContourLines) TerrainMaterial.EnableKeyword("_CONTOUR_1_10_100_1000");
        else TerrainMaterial.DisableKeyword("_CONTOUR_1_10_100_1000");
    }

    public void SetFlatShading()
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

    public void SetCarving()
    {
        TerrainMaterial.SetFloat("_CarvingEnabled", enableCarving ? 1f : 0f);
    }

    public void SetRenderPaths()
    {
        TerrainMaterial.SetFloat("_RenderRoads", renderPaths ? 1f : 0f);
    }

    public void SetSkybox()
    {
        Camera.main.clearFlags = showSkybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
    }

    public void SetWaterMesh()
    {
        waterMesh.SetActive(showWaterMesh);
    }
    #endregion
}

