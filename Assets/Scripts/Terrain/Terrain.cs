using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

public class Terrain : MonoBehaviour
{
    [Header("Terrain Config")]
    public Vector3 sizeWorld = new Vector3(1024, 100, 1024);
    public int lodLevelsCount = 1;

    [Header("Heightmap Config")]
    public int heightmapResolution = 1024;

    [Header("Quadtree Config")]
    public int nodeResolution = 128;
    public bool nodeSkirts = false;

    [Header("Renderer Config")]
    public int maxNodesToRender = 100;

    private Bounds boundsWorld;
    private Texture2D heightmap;
    private TerrainQuadtree quadtree;
    public LODDistances LODDistances { get; private set; }
    private new TerrainRenderer renderer;

    private void Awake()
    {
        LODDistances = GetComponent<LODDistances>();
        quadtree = GetComponent<TerrainQuadtree>();
        renderer = GetComponent<TerrainRenderer>();

        quadtree.Initialize(this, nodeResolution, lodLevelsCount, maxNodesToRender);
    }

    private void OnDrawGizmos()
    {
        LODDistances?.DebugWithGizmos(transform.position);
    }

    private void OnValidate()
    {
        sizeWorld = Vector3.Max(sizeWorld, new Vector3(1, 0, 1));
        lodLevelsCount = Mathf.Max(lodLevelsCount, 0);
        heightmapResolution = Mathf.Max(heightmapResolution, 8);
        nodeResolution = Mathf.Max(nodeResolution, 8);
    }
}
