using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Nov 13 2018
/// ************************************************** ///


public class TerrainRenderer : MonoBehaviour
{
    //        public static int MaxNodesToRender = 500;

    //        public int InstanceCount { get; private set; }
    //        //public LightTerrain Terrain { get; private set; }
    //        public bool IsInitialized { get; private set; }
    //        public bool DrawBounds { get; private set; }

    //        private Mesh instanceMesh;
    //        private Material instanceMaterial;

    //        private ComputeBuffer instanceBuffer;
    //        private ComputeBuffer argsBuffer;
    //        private QuadtreeNode.RenderDescriptor[] instanceData;
    //        private uint[] args = new uint[5] { 0, 0, 0, 0, 0 };
    //        private Bounds combinedBounds;

    //        //private MeshCollider meshCollider;
    //        //MaterialPropertyBlock properties;

    //        public void Initialize(int gridSize, bool addSkirts)
    //        {
    //            instanceMaterial = Resources.Load<Material>("TerrainMatInstanced");
    //            Debug.Assert(instanceMaterial != null, "Instance Material NULL!");

    //            instanceMesh = Utils.GenerateGrid2D(gridSize, addSkirts);

    //            instanceBuffer = new ComputeBuffer(MaxNodesToRender, QuadtreeNode.RenderDescriptor.Size, ComputeBufferType.Default);
    //            //positionBuffer = new ComputeBuffer(TerrainQuadtree.MaxNodesToRender, 16, ComputeBufferType.Default);
    //            argsBuffer = new ComputeBuffer(1, args.Length * sizeof(uint), ComputeBufferType.IndirectArguments);

    //            instanceData = new QuadtreeNode.RenderDescriptor[MaxNodesToRender];
    //            //positions = new Vector4[TerrainQuadtree.MaxNodesToRender];

    //            //properties = new MaterialPropertyBlock();

    //            //meshCollider = GetComponent<MeshCollider>();

    //            //UpdateBuffers();
    //            IsInitialized = true;
    //        }

    //        void Update()
    //        {
    //            // Update starting position buffer
    //            //if (testing.quadtree.HasSelectionChanged)
    //            //    UpdateBuffers();

    //            //if (Input.GetKey(KeyCode.Space))
    //            //{
    //            //    //BakeMesh();
    //            //}

    //            // Render
    //            if (InstanceCount > 0)
    //                Graphics.DrawMeshInstancedIndirect(instanceMesh, 0, instanceMaterial, combinedBounds, argsBuffer);//, 0, properties);
    //        }

    //        //void BakeMesh()
    //        //{
    //        //    Mesh mesh = Utils.GenerateGrid2D(128, true);
    //        //    meshCollider.sharedMesh = mesh;
    //        //}

    //        private void OnDrawGizmos()
    //        {
    //            if (DrawBounds)
    //            {
    //                Gizmos.color = Color.red;
    //                Gizmos.DrawWireCube(combinedBounds.center, combinedBounds.size);
    //            }
    //        }

    //        public void UpdateBuffers(int instanceCount, QuadtreeNode[] nodesToRender)
    //        {
    //            InstanceCount = instanceCount;

    //            if (InstanceCount <= 0) return;

    //            Vector3 min = Vector3.positiveInfinity;
    //            Vector3 max = Vector3.negativeInfinity;

    //            for (int i = 0; i < InstanceCount; i++)
    //            {
    //                Debug.Assert(nodesToRender[i].IsSelected, "Rendering node NOT selected! " + nodesToRender[i].Level + " " + nodesToRender[i].Quadrant.ToString());

    //                instanceData[i] = nodesToRender[i].Descriptor;

    //                min = Vector3.Min(min, nodesToRender[i].Bounds.min);
    //                max = Vector3.Max(max, nodesToRender[i].Bounds.max);
    //            }

    //            instanceBuffer.SetData(instanceData, 0, 0, InstanceCount);
    //            instanceMaterial.SetBuffer("instanceBuffer", instanceBuffer);

    //            combinedBounds = new Bounds((max - min) / 2f + min, (max - min));

    //            //Debug.Log(combinedBounds + " || " + min + " | " + max);

    //            // Indirect args
    //            if (instanceMesh != null)
    //            {
    //                args[0] = (uint)instanceMesh.GetIndexCount(0);
    //                args[1] = (uint)InstanceCount;
    //                args[2] = (uint)instanceMesh.GetIndexStart(0);
    //                args[3] = (uint)instanceMesh.GetBaseVertex(0);
    //            }
    //            else
    //            {
    //                args[0] = args[1] = args[2] = args[3] = 0;
    //            }
    //            argsBuffer.SetData(args);


    //        }

    //        void OnApplicationQuit()
    //        {
    //            //if (positionBuffer != null)
    //            //    positionBuffer.Release();
    //            //positionBuffer = null;

    //            if (instanceBuffer != null)
    //                instanceBuffer.Release();
    //            instanceBuffer = null;

    //            if (argsBuffer != null)
    //                argsBuffer.Release();
    //            argsBuffer = null;
    //        }
}