using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Jun 28 2019
/// ************************************************** ///

public class TerrainRenderer : MonoBehaviour
{
    public ProceduralTerrain Terrain { get; private set; }
    public int InstanceCount { get; private set; }
    //public LightTerrain Terrain { get; private set; }
    public bool IsInitialized { get; private set; }
    public bool debugRenderBounds;
    public bool debugNodesMesh;

    //private Mesh instanceMesh;
    public Material NodeMaterial { get; private set; }

    private ComputeBuffer instanceBuffer;
    //private ComputeBuffer positionBuffer;
    private ComputeBuffer argsBuffer;
    private QuadtreeNode.RenderDescriptor[] instanceData;
    private uint[] args = new uint[5] { 0, 0, 0, 0, 0 };
    private Bounds combinedBounds;

    //private MeshCollider meshCollider;
    //MaterialPropertyBlock properties;

    public void Initialize(ProceduralTerrain terrain)
    {
        Terrain = terrain;
        Initialize();
    }

    private void Initialize()
    {
        NodeMaterial = Resources.Load<Material>("TerrainMaterialInstanced");
        Debug.Assert(NodeMaterial != null, "Terrain Material is NULL!");

        //instanceMesh = TerrainUtils.GenerateGrid2D(Terrain.nodeResolution, Terrain.nodeSkirts);

        instanceBuffer = new ComputeBuffer(Terrain.maxNodesToRender, QuadtreeNode.RenderDescriptor.Size, ComputeBufferType.Default);
        //positionBuffer = new ComputeBuffer(Terrain.maxNodesToRender, 4 * sizeof(float), ComputeBufferType.Default);
        argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);

        instanceData = new QuadtreeNode.RenderDescriptor[Terrain.maxNodesToRender];
        //positions = new Vector4[TerrainQuadtree.MaxNodesToRender];

        //properties = new MaterialPropertyBlock();

        //meshCollider = GetComponent<MeshCollider>();

        //UpdateBuffers();
        IsInitialized = true;
    }

    void Update()
    {
        // Update starting position buffer
        //if (testing.quadtree.HasSelectionChanged)
        //    UpdateBuffers();

        //if (Input.GetKey(KeyCode.Space))
        //{
        //    //BakeMesh();
        //}

        // Render
        if (InstanceCount > 0)
            Graphics.DrawMeshInstancedIndirect(Terrain.NodeMesh, 0, NodeMaterial, combinedBounds, argsBuffer, 0, null, UnityEngine.Rendering.ShadowCastingMode.On, true);//, 0, properties);
    }

    //void BakeMesh()
    //{
    //    Mesh mesh = Utils.GenerateGrid2D(128, true);
    //    meshCollider.sharedMesh = mesh;
    //}

    public void DebugWithGizmos()
    {
        if (debugRenderBounds)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(combinedBounds.center, combinedBounds.size);

        }

        if (debugNodesMesh)
        {
            for (int i = 0; i < InstanceCount; i++)
            {
                QuadtreeNode.RenderDescriptor desc = instanceData[i];
                Gizmos.color = TerrainUtils.ColorCycle(desc.nodeLOD);
                Gizmos.DrawWireMesh(Terrain.NodeMesh, 0, desc.nodePosition, Quaternion.identity, desc.nodeScale);
            }
        }
    }

    public void UpdateBuffers(int instanceCount, QuadtreeNode[] nodesToRender)
    {
        InstanceCount = instanceCount;

        if (InstanceCount == 0) return;

        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;

        for (int i = 0; i < InstanceCount; i++)
        {
            Debug.Assert(nodesToRender[i].IsSelected, "Rendering node NOT selected! " + nodesToRender[i].Level + " " + nodesToRender[i].Quadrant.ToString());

            instanceData[i] = nodesToRender[i].Descriptor;
            //Debug.Log(instanceData[i].ToString());
            min = Vector3.Min(min, nodesToRender[i].Bounds.min);
            max = Vector3.Max(max, nodesToRender[i].Bounds.max);
        }

        instanceBuffer.SetData(instanceData, 0, 0, InstanceCount);
        NodeMaterial.SetBuffer("_NodeBuffer", instanceBuffer);

        combinedBounds = new Bounds((max - min) / 2f + min, (max - min));

        //Debug.Log(combinedBounds + " || " + min + " | " + max);

        /// Indirect args
        if (Terrain.NodeMesh != null)
        {
            args[0] = (uint)Terrain.NodeMesh.GetIndexCount(0);
            args[1] = (uint)InstanceCount;
            args[2] = (uint)Terrain.NodeMesh.GetIndexStart(0);
            args[3] = (uint)Terrain.NodeMesh.GetBaseVertex(0);
        }
        else
        {
            args[0] = args[1] = args[2] = args[3] = 0;
        }
        argsBuffer.SetData(args);
    }

    public void Reset()
    {
        Debug.Assert(IsInitialized, "A quadtree must be initialized before it can be reset.");
        Debug.Assert(Terrain != null, "ProceduralTerrain reference is null.");

        Release();
        Initialize();
    }

    public void Release()
    {
        //positionBuffer?.Release();
        //positionBuffer = null;

        instanceBuffer?.Release();
        instanceBuffer = null;

        argsBuffer?.Release();
        argsBuffer = null;
    }

    void OnApplicationQuit()
    {
        Release();
    }
}