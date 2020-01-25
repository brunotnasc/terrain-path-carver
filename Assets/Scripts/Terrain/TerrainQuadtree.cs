using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Oct 1st 2018
/// ************************************************** ///


///  ***************************************************************************************************************
///  ***************************************************************************************************************
/// <summary>
/// 
/// TODO:
/// - Custom inspector
/// 
/// 
/// </summary>
public class TerrainQuadtree : MonoBehaviour
{
    public enum TraverseExecutionOrder { TopDown, BottomUp }

    public ProceduralTerrain Terrain { get; private set; }
    public Camera ReferenceCamera { get; set; }
    public QuadtreeNodePool NodePool { get; private set; }
    public QuadtreeNode Root { get; private set; }
    public LODDistances LODDistances { get { return Terrain.LODDistances; } }
    public int LODCount { get; private set; }
    public int LastLevel { get { return LODCount - 1; } }
    public int NodeResolution { get; private set; }
    public bool IsInitialized { get; private set; } = false;
    public bool HasSelectionChanged { get; private set; } = true;

    public bool useFrustumCulling = true;

    #region Debug
    public bool freezeSelection;
    public bool debugNodes;
    public bool debugSelected;
    public bool debugFrustum;
    public bool debugLODDistances;
    [Range(0, 1)] public float debugSelectedAlpha = 0.25f;
    #endregion

    public QuadtreeNode[] NodesToRender { get; private set; }
    public int SelectionCount { get; private set; } = 0;

    private Plane[] m_frustumPlanes;

    public void Initialize(ProceduralTerrain terrain)
    {
        Terrain = terrain;
        Initialize();
    }

    private void Initialize()
    {
        NodeResolution = Terrain.nodeLOD;
        LODCount = Terrain.quadtreeLODCount;
        Debug.Assert(LODCount == (LODDistances.LODCount + 1), "LODCount different from LODDistances!");

        NodesToRender = new QuadtreeNode[Terrain.maxNodesToRender];

        NodePool = new QuadtreeNodePool(this, 256, 32);
        Debug.Assert(NodePool.IsInitiliazed, "QuadtreeNodePool not initialized!");

        Root = NodePool.GetNode();
        Root.Initialize(null, QuadtreeNode.NodeQuadrant.Root);

        ReferenceCamera = Camera.main;
        Debug.Assert(ReferenceCamera != null, "Main camera not found!");

        m_frustumPlanes = new Plane[6];
        IsInitialized = true;

        Debug.Log("TerrainQuadtree initialized. | Root Min: " + Root.Bounds.min + " | Root Center: " + Root.Bounds.center + " | LODLevels: " + LODCount);
    }

    /// <summary>
    /// 
    /// </summary>
    public void Update()
    {
        if (freezeSelection) return;

        //return;
        if (!ReferenceCamera.transform.hasChanged) return;

        GeometryUtility.CalculateFrustumPlanes(ReferenceCamera, m_frustumPlanes);

        //Matrix4x4 M = Matrix4x4.identity;
        //Matrix4x4 V = ReferenceCamera.worldToCameraMatrix;
        //Matrix4x4 P = ReferenceCamera.projectionMatrix;
        ////Vector3 a = (ReferenceCamera.transform.position + ReferenceCamera.transform.forward * 10f);
        //Vector3 a = Testing.Instance.target.transform.position;
        //Vector4 b = new Vector4(a.x, a.y, a.z, 1f);
        //Vector4 t = (P*V*M) * b;
        //Debug.Log(a + " T: " + t + " | " + t/t.w);

        //MVP = ReferenceCamera.projectionMatrix * ReferenceCamera.worldToCameraMatrix;

        //Debug.Log("Clearing " + SelectionCount);
        //int counter = 0;
        //for (int i = 0; i < MaxNodesToRender; i++)
        //{
        //    if (NodesToRender[i] != null) counter++;
        //}

        //Debug.Assert(counter == SelectionCount, "NOT clearing all nodes! " + counter + " != " + SelectionCount);

        /// LODSelection
        System.Array.Clear(NodesToRender, 0, SelectionCount);
        SelectionCount = 0;
        HasSelectionChanged = false;

        //counter = 0;
        //for (int i = 0; i < MaxNodesToRender; i++)
        //{
        //    if (NodesToRender[i] != null) counter++;
        //}

        //Debug.Assert(counter == 0, "NOT all were nodes! " + counter + " != " + SelectionCount);

        //Debug.Assert(NodesToRender[0] == null, "NodesToRender (0) NOT NULL!");
        //Debug.Assert(NodesToRender[SelectionCount] == null, "NodesToRender NOT NULL!");

        Traverse(Root, SelectLOD, TraverseExecutionOrder.TopDown);

        //if (HasSelectionChanged)
        //{
        Terrain.Renderer.UpdateBuffers(SelectionCount, NodesToRender);
        //}
    }

    public void Release()
    {
        Debug.Assert(IsInitialized, "Releasing quadtree not initialized.");

        Root.Release();
        Root = null;

        for (int i = 0; i < NodesToRender.Length; i++) NodesToRender[i] = null;
        NodesToRender = null;

        NodePool.Release();
        NodePool = null;

        m_frustumPlanes = null;
        IsInitialized = false;
    }

    public void Reset()
    {
        Debug.Assert(IsInitialized, "A quadtree must be initialized before it can be reset.");
        Debug.Assert(Terrain != null, "ProceduralTerrain reference is null.");

        Release();
        Initialize();
    }

    public void DebugWithGizmos()
    {
        if (debugNodes)
        {
            Traverse(Root, DebugNode, TraverseExecutionOrder.BottomUp);
        }

        if (debugLODDistances)
        {
            LODDistances.DebugWithGizmos(ReferenceCamera.transform.position);
        }

        if (debugFrustum)
        {
            Gizmos.color = Color.white;
            Gizmos.matrix = ReferenceCamera.transform.localToWorldMatrix;
            Gizmos.DrawFrustum(
                Vector3.zero,
                ReferenceCamera.fieldOfView,
                ReferenceCamera.farClipPlane,
                ReferenceCamera.nearClipPlane,
                ReferenceCamera.aspect);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }

    /// <summary>
    /// Traveses the quadtree recursively.
    /// </summary>
    /// <param name="node"></param>
    /// <param name="action"></param>
    /// <param name="order"></param>
    void Traverse(QuadtreeNode node, System.Action<QuadtreeNode> action, TraverseExecutionOrder order = TraverseExecutionOrder.BottomUp, System.Func<QuadtreeNode, bool> stopTest = null)
    {
        Debug.Assert(action != null, "Traverse Action cannot be null!");

        if (node != null)
        {
            if (order == TraverseExecutionOrder.TopDown)
            {
                action(node);
            }

            if (stopTest != null && stopTest(node))
            {
                return;
            }

            Traverse(node.TL, action, order, stopTest);
            Traverse(node.TR, action, order, stopTest);
            Traverse(node.BL, action, order, stopTest);
            Traverse(node.BR, action, order, stopTest);

            if (order == TraverseExecutionOrder.BottomUp)
            {
                action(node);
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="node"></param>
    void SelectLOD(QuadtreeNode node)
    {
        bool cull = useFrustumCulling && !node.IsInFrustum(m_frustumPlanes);
        bool wasSelected = node.IsSelected;
        node.IsSelected = false;

        /// Refinement *****************************
        if (node.Level < LastLevel)
        {
            Debug.Assert(node.LOD > 0);

            BoundingSphere camSphere = new BoundingSphere(
                ReferenceCamera.transform.position,
                LODDistances.Distances[node.LOD - 1]);

            if (!cull && TerrainUtils.BoxIntersectsSphere(node.Bounds, camSphere))
            {
                if (!node.IsRefined)
                {
                    node.Refine();
                }
            }
            else
            {
                if (node.IsRefined)
                {
                    node.Unrefine();
                }
            }
        }

        /// Selection ******************************
        if (!cull && node.IsLeaf && SelectionCount < Terrain.maxNodesToRender)
        {
            node.IsSelected = true;
            NodesToRender[SelectionCount] = node;
            SelectionCount++;

            //for (int i = 0; i < SelectionCount; i++)
            //{
            //    if (NodesToRender[i] == null)
            //    {
            //        Debug.LogError("Node NULL");
            //    }
            //    else if (!NodesToRender[i].IsSelected)
            //    {
            //        Debug.LogError("Node NOT selected. leaf? " + NodesToRender[i].IsLeaf + " " + NodesToRender[i].Level + " " + NodesToRender[i].Quadrant.ToString() + " | SelCount: " + SelectionCount + " | Index: " + i);
            //    }
            //}
        }

        HasSelectionChanged |= wasSelected != node.IsSelected;

        //if (node.Level >= LastLODLevel)
        //    return;
    }

    void ReleaseNode(QuadtreeNode node)
    {
        if (node != null)
        {
            node.Release();
            node.Parent.Unrefine(); /// Forces all nodes to be fully refined or fully unrefined
        }
    }

    void DebugNode(QuadtreeNode node)
    {
        node?.DebugWithGizmos();
    }

    private void OnApplicationQuit()
    {
        Release();
    }
}

///  ***************************************************************************************************************
///  ***************************************************************************************************************
/// <summary>
/// </summary>
public class QuadtreeNode
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    public struct RenderDescriptor
    {
        public const int Size = 32;

        public Vector3 nodePosition;
        public Vector3 nodeScale;
        public int nodeLOD;
        public float padding;

        public RenderDescriptor(Vector3 pos, Vector3 scale, int LOD)
        {
            nodePosition = pos;
            nodeScale = scale;
            nodeLOD = LOD;
            padding = 0f;
        }

        public override string ToString()
        {
            return string.Format("Node Position: {0:2} | Node Scale: {1:2}", nodePosition, nodeScale);
        }
    }

    public enum NodeQuadrant : int { Root = -1, TopLeft = 0, TopRight = 1, BottomLeft = 2, BottomRight = 3 }

    public NodeQuadrant Quadrant { get; private set; }
    public Bounds Bounds { get; private set; }
    public Vector3 Position { get { return Bounds.center; } }
    public Vector3 Size { get { return Bounds.size; } }
    public int Level { get; private set; } = -1;
    public int LOD { get { return quadtree.LastLevel - Level; } }
    public bool IsInitiliazed { get; private set; }
    public bool IsRefined { get; private set; }
    public bool IsLeaf { get { return !IsRefined; } }
    public RenderDescriptor Descriptor { get; private set; }

    /// JUST FOR TEST. REMOVE THIS. (Maybe not)
    public bool IsSelected { get; set; }

    public QuadtreeNode Parent { get; private set; }
    public QuadtreeNode TL { get { return children?[(int)NodeQuadrant.TopLeft]; } }
    public QuadtreeNode TR { get { return children?[(int)NodeQuadrant.TopRight]; } }
    public QuadtreeNode BL { get { return children?[(int)NodeQuadrant.BottomLeft]; } }
    public QuadtreeNode BR { get { return children?[(int)NodeQuadrant.BottomRight]; } }

    private TerrainQuadtree quadtree;
    private QuadtreeNode[] children;

    public QuadtreeNode(TerrainQuadtree quadtree)
    {
        Debug.Assert(quadtree != null, "Quadtree NULL.");

        this.quadtree = quadtree;
        children = new QuadtreeNode[4];
    }

    ~QuadtreeNode()
    {
        Release();
    }

    /// <summary>
    /// Initialize non-root nodes.
    /// </summary>
    /// <param name="parent"></param>
    /// <param name="quadrant"></param>
    public void Initialize(QuadtreeNode parent, NodeQuadrant quadrant)
    {
        Quadrant = quadrant;
        Parent = parent;
        Level = (parent == null) ? 0 : parent.Level + 1;
        RecalculateNodeBounds();

        IsRefined = false;
        IsSelected = false;
        IsInitiliazed = true;
    }

    public void Refine()
    {
        Debug.Assert(!IsRefined, "Node already refined.");
        Debug.Assert(!quadtree.NodesToRender.Contains(this), "Refining selected node! " + Level + " " + Quadrant.ToString() + " | SelCount: " + quadtree.SelectionCount);

        /// TODO: Use node pool
        children[(int)NodeQuadrant.TopLeft] = quadtree.NodePool.GetNode();
        children[(int)NodeQuadrant.TopRight] = quadtree.NodePool.GetNode();
        children[(int)NodeQuadrant.BottomLeft] = quadtree.NodePool.GetNode();
        children[(int)NodeQuadrant.BottomRight] = quadtree.NodePool.GetNode();

        TL.Initialize(this, NodeQuadrant.TopLeft);
        TR.Initialize(this, NodeQuadrant.TopRight);
        BL.Initialize(this, NodeQuadrant.BottomLeft);
        BR.Initialize(this, NodeQuadrant.BottomRight);

        IsRefined = true;
    }

    public void Unrefine()
    {
        Debug.Assert(IsRefined, "Node already unrefined.");
        Debug.Assert(!quadtree.NodesToRender.Contains(this), "Releasing selected node! " + Level + " " + Quadrant.ToString() + " | SelCount: " + quadtree.SelectionCount);

        TL.Release();
        TR.Release();
        BL.Release();
        BR.Release();

        children[0] = children[1] = children[2] = children[3] = null;

        IsRefined = false;
    }

    public void Release()
    {
        if (IsRefined)
        {
            Unrefine();
        }

        /// Relase stuff here
        Parent = null;
        Level = -1;
        IsInitiliazed = false;

        quadtree.NodePool.ReleaseNode(this);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="node"></param>
    public void DebugWithGizmos()
    {
        Color c = TerrainUtils.ColorCycle(LOD);

        if (IsSelected && quadtree.debugSelected)
        {
            Gizmos.color = new Color(c.r, c.g, c.b, quadtree.debugSelectedAlpha);
            Gizmos.DrawCube(Bounds.center, Bounds.size);
        }

        Gizmos.color = c;
        Gizmos.DrawWireCube(Bounds.center, Bounds.size);
    }

    public bool IsInFrustum(Plane[] frustumPlanes)
    {
        return GeometryUtility.TestPlanesAABB(frustumPlanes, Bounds);
    }

    /// <summary>
    /// Call this only after setting the node Quadrant.
    /// </summary>
    /// <param name="parent"></param>
    /// <param name="quadrant"></param>
    /// <returns></returns>
    public void RecalculateNodeBounds(bool recalculateChildren = true)
    {
        Vector3 size = Vector3.zero;
        Vector3 offset = Vector3.zero;

        if (Quadrant != NodeQuadrant.Root)
        {
            offset = Parent.Bounds.size / 4f;
            size = new Vector3(Parent.Bounds.size.x / 2f, Parent.Bounds.size.y, Parent.Bounds.size.z / 2f);
        }

        switch (Quadrant)
        {
            case NodeQuadrant.Root:
                Bounds = new Bounds(quadtree.Terrain.sizeWorld / 2f, quadtree.Terrain.sizeWorld);
                break;

            case NodeQuadrant.TopLeft:
                Bounds = new Bounds(Parent.Bounds.center + new Vector3(-offset.x, 0f, offset.z), size);
                break;

            case NodeQuadrant.TopRight:
                Bounds = new Bounds(Parent.Bounds.center + new Vector3(offset.x, 0f, offset.z), size);
                break;

            case NodeQuadrant.BottomLeft:
                Bounds = new Bounds(Parent.Bounds.center + new Vector3(-offset.x, 0f, -offset.z), size);
                break;

            case NodeQuadrant.BottomRight:
                Bounds = new Bounds(Parent.Bounds.center + new Vector3(offset.x, 0f, -offset.z), size);
                break;

            default:
                Bounds = new Bounds();
                break;
        }

        Descriptor = new RenderDescriptor(Position, Size, LOD);

        if (recalculateChildren && IsRefined)
        {
            foreach (QuadtreeNode child in children) child.RecalculateNodeBounds();
        }
    }
}

///  ***************************************************************************************************************
///  ***************************************************************************************************************
/// <summary>
/// </summary>
public class QuadtreeNodePool
{
    public int NodeCount { get; private set; } = 0;
    public int NodesInUse { get { return NodeCount - nodePool.Count; } }
    public bool IsEmpty { get { return nodePool.Count == 0; } }
    public bool IsInitiliazed { get; private set; }

    private Stack<QuadtreeNode> nodePool;

    private readonly TerrainQuadtree quadtree;
    private readonly int resizeValue;

    public QuadtreeNodePool(TerrainQuadtree quadtree, int initialCapacity, int resizeValue)
    {
        Debug.Assert(quadtree != null, "TerrainQuadtree cannot be NULL!");
        Debug.Assert(resizeValue > 0, "Invalid QuadtreeNodePool Resize Value (" + resizeValue + ")!");

        this.quadtree = quadtree;
        this.resizeValue = resizeValue;
        Initialize(initialCapacity);
    }

    public void Initialize(int initialCapacity)
    {
        nodePool = new Stack<QuadtreeNode>(initialCapacity);

        for (int i = 0; i < initialCapacity; i++)
        {
            nodePool.Push(new QuadtreeNode(quadtree));
        }
        NodeCount += initialCapacity;

        Debug.Assert(nodePool.Count == initialCapacity);

        IsInitiliazed = true;
    }

    public QuadtreeNode GetNode()
    {
        if (IsEmpty)
        {
            Resize();
        }

        return nodePool.Pop();
    }

    public void ReleaseNode(QuadtreeNode node)
    {
        Debug.Assert(!node.IsInitiliazed, "Nodes sent to the Node Pool must be uninitialized.");

        if (node.IsInitiliazed)
        {
            node.Release();
        }

        nodePool.Push(node);
    }

    private void Resize()
    {
        for (int i = 0; i < resizeValue; i++)
        {
            nodePool.Push(new QuadtreeNode(quadtree));
        }
        NodeCount += resizeValue;
    }

    public void Release()
    {
        nodePool.Clear();
        nodePool = null;
        NodeCount = 0;
        IsInitiliazed = false;
    }
}