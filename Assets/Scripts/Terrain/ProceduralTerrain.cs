using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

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
    public TerrainRenderer Renderer { get; private set; }
    public Mesh NodeMesh { get; private set; }

    private Bounds boundsWorld;
    private Texture2D heightmap;
    private TerrainQuadtree quadtree;

    private void Awake()
    {
        LODDistances = GetComponent<LODDistances>();
        quadtree = GetComponent<TerrainQuadtree>();
        Renderer = GetComponent<TerrainRenderer>();

        LODDistances.Recalculate(lodCount, nodeResolution, 2f, LODDistances.RangeType.Exponential);

        //quadtree.Initialize(this);
    }

    private void OnDrawGizmos()
    {
        LODDistances?.DebugWithGizmos(transform.position);
    }

    private void OnValidate()
    {
        sizeWorld = Vector3.Max(sizeWorld, new Vector3(1, 0, 1));
        lodCount = Mathf.Max(lodCount, 1);
        heightmapResolution = Mathf.Max(heightmapResolution, 8);
        nodeResolution = Mathf.Max(nodeResolution, 8);
    }
}
