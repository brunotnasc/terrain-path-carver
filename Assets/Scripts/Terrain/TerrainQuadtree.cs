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
    public static float MinLODDistanceScale = 1f;

    public enum TraverseExecutionOrder { TopDown, BottomUp }

    public Terrain Terrain { get; private set; }
    public Camera ReferenceCamera { get; set; }
    public QuadtreeNodePool NodePool { get; private set; }
    public QuadtreeNode Root { get; private set; }
    public LODDistances LODDistances { get { return Terrain.LODDistances; } }
    public int LODLevels { get; private set; }
    public int LastLODLevel { get { return LODLevels - 1; } }
    public int NodeGridSize { get; private set; }

    public int MaxNodeCount { get { return (int)Mathf.Pow(2f, LODLevels); } }
    public bool IsInitiliazed { get; private set; } = false;
    public bool UseFrustumCulling { get; private set; } = true;
    public bool HasSelectionChanged { get; private set; } = true;

    #region Debug
    public bool DebugFrustum { get; set; }
    public bool DebugDistances { get; set; }
    public bool DebugNodes { get; set; }
    public bool DebugSelected { get; set; }
    #endregion

    public QuadtreeNode[] NodesToRender { get; private set; }
    public int SelectionCount { get; private set; } = 0;

    private Plane[] m_frustumPlanes;



    public void Initialize(Terrain terrain, int nodeGridSize, int lodLevelsCount, int maxNodesToRender)
    {
        Terrain = terrain;
        NodeGridSize = nodeGridSize;
        LODLevels = lodLevelsCount;
        NodesToRender = new QuadtreeNode[maxNodesToRender];

        NodePool = new QuadtreeNodePool(this, 512, 32);
        Debug.Assert(NodePool.IsInitiliazed, "QuadtreeNodePool NOT initialized!");

        Vector3 terrainSizeWorld = Terrain.sizeWorld;

        Root = NodePool.GetNode(); // new QuadtreeNode(this);
        Root.Initialize(null, QuadtreeNode.NodeQuadrant.Root);

        ReferenceCamera = Camera.main;
        Debug.Assert(ReferenceCamera != null, "Main camera not found!");

        LODDistances.Recalculate(
            Mathf.Sqrt(2f * Mathf.Pow(nodeWorldSize * MinLODDistanceScale, 2f)),
            //Mathf.Sqrt(2f * maxRasterDim * maxRasterDim) / 2f,
            Mathf.Sqrt(2f * Mathf.Pow(terrainSizeWorld.x, 2f)) / 8f, /// half of the terrain diagonal
                    LODLevels);

        m_frustumPlanes = new Plane[6];
        IsInitiliazed = true;

        Debug.Log("TerrainQuadtree initialized. | Root Min: " + Root.Bounds.min + " | Root Center: " + Root.Bounds.center + " | LODLevels: " + LODLevels);
    }

    /// <summary>
    /// 
    /// </summary>
    public void Update()
    {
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

        if (HasSelectionChanged)
        {
            global::Terrain.Renderer.UpdateBuffers(SelectionCount, NodesToRender);
        }
    }

    public void Release()
    {
        Debug.Assert(IsInitiliazed, "Releasing quadtree not initialized.");

        //nodesToRender.Clear();
        Root?.Release();
        Root = null;
        HeightmapAtlas?.Release();
        HeightmapAtlas = null;
        NodePool?.Release();
        NodePool = null;
        NodesToRender = null;
        m_frustumPlanes = null;
        LODDistances = null;
        IsInitiliazed = false;
    }

    public void Reset()
    {
        Debug.Assert(IsInitiliazed, "A quadtree must be initialized before it can be reset.");

        Release();
        Initialize(NodeGridSize, NodeRasterSizePadded);
    }

    public void DebugWithGizmos()
    {
        if (DebugNodes)
        {
            Traverse(Root, DebugNode, TraverseExecutionOrder.BottomUp);
        }

        if (DebugDistances)
        {
            LODDistances.DebugWithGizmos(ReferenceCamera.transform.position);
        }

        if (DebugFrustum)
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
    /// 
    /// </summary>
    /// <returns></returns>
    //int CalculateLODLevels()
    //{
    //    int max = (int)Mathf.Log(Mathf.NextPowerOfTwo(global::Terrain.TerrainRasterSize.x), 2f);
    //    int min = (int)Mathf.Log(Mathf.NextPowerOfTwo(NodeGridSize), 2f);
    //    return max - min + 1;
    //}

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
        bool cull = UseFrustumCulling && !node.IsInFrustum(m_frustumPlanes);
        bool wasSelected = node.IsSelected;
        node.IsSelected = false;
        node.LoadHeightmap();

        /// Refinement *****************************
        if (node.Level < LastLODLevel)
        {
            BoundingSphere camSphere = new BoundingSphere(
                ReferenceCamera.transform.position,
                LODDistances.Radii[node.Level + 1]);

            if (!cull && Utils.BoxIntersectsSphere(node.Bounds, camSphere))
            {
                if (!node.IsRefined && node.IsInsideRasterBounds)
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
        if (!cull && node.IsLeaf && SelectionCount < TerrainRenderer.MaxNodesToRender)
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

    //bool IsNodeInsideTerrainBounds(QuadtreeNode node)
    //{
    //    int scale = (int)Mathf.Pow((float)NodeGridSize, (float)node.RasterLODLevel);

    //    Vector2Int size = new Vector2Int(
    //        Utils.NextMultiple(Terrain.HeightmapLoader.fileHeader.rasterWidthPixels, NodeGridSize) / scale,
    //        Utils.NextMultiple(Terrain.HeightmapLoader.fileHeader.rasterHeightPixels, NodeGridSize) / scale);

    //    //Debug.Log("Scale: " + scale + " | size: " + size);

    //    if (node.RasterPosition.x > size.x ||
    //        node.RasterPosition.y > size.y)
    //    {
    //        return false;
    //    }
    //    else
    //    {
    //        return true;
    //    }
    //}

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

    ~TerrainQuadtree()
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
        public const int Size = 52;

        private Vector3 nodePosition;
        private Vector3 nodeScale;
        private Vector2 nodeMinMax;
        private Vector2 pageTL;
        private Vector2 pageSize;
        private int LODLevel;

        public RenderDescriptor(Vector3 pos, Vector3 scale, Vector2 minmax, Vector2 tl, Vector2 size, int level)
        {
            nodePosition = pos;
            nodeScale = scale;
            nodeMinMax = minmax;
            pageTL = tl;
            pageSize = size;
            LODLevel = level;
        }

        public override string ToString()
        {
            return nodePosition.ToString("F2") + " " + nodeMinMax.ToString("F2") + " " + pageTL.ToString("F2") + " " + pageSize.ToString("F2");
        }
    }

    public enum NodeQuadrant : int { Root = -1, TopLeft = 0, TopRight = 1, BottomLeft = 2, BottomRight = 3 }

    public NodeQuadrant Quadrant { get; private set; }
    public Bounds Bounds { get; private set; }
    public Vector3 Position { get { return Bounds.center; } }
    public Vector3 Size { get { return Bounds.size; } }
    //public Vector4 PositionNScale { get { return new Vector4(Position.x, Position.y, Position.z, Mathf.Max(Size.x, Size.z)); } }
    public Vector2 MinMax { get { return new Vector2(MinHeight, MaxHeight); } }
    public float MinHeight { get; private set; }
    public float MaxHeight { get; private set; }
    public float NodeHeight { get { return MaxHeight - MinHeight; } }
    public Vector2Int RasterPosition { get; private set; } // TL pixel position
    public Vector2Int RasterSize { get; private set; } // TL pixel position
    public Vector2Int BlockID { get; private set; }
    public int Level { get; private set; } = -1;
    public int RasterLODLevel { get { return quadtree.LastLODLevel - Level; } }
    public bool IsInitiliazed { get; private set; }
    public bool IsHeightmapLoaded { get; private set; }
    public bool IsRefined { get; private set; }
    public bool IsLeaf { get { return !IsRefined; } }
    public bool IsInsideRasterBounds { get; private set; }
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
        CalculateNodeInfo(parent, quadrant, Level);

        IsHeightmapLoaded = false;
        IsRefined = false;
        IsSelected = false;
        IsInitiliazed = true;
    }

    public void LoadHeightmap()
    {
        if (IsHeightmapLoaded || !IsInsideRasterBounds)
        {
            return;
        }

        //Debug.Log("Loading block: " + BlockID.x + " " + BlockID.y + " " + RasterLODLevel);

        Debug.Assert(HeightmapPage == null, "Node already have an Atlas Page!");

        HeightmapPage = quadtree.HeightmapAtlas.GetPage();
        HeightmapPage.Load(HeightmapLoader.GetRawBlock(BlockID.x, BlockID.y, RasterLODLevel));
        IsHeightmapLoaded = true;

        quadtree.CalculateMinMax(this);

        Descriptor = new RenderDescriptor(Position, Size, MinMax, HeightmapPage.TL, HeightmapPage.Size, RasterLODLevel);
    }

    public void Refine()
    {
        Debug.Assert(!IsRefined, "Node already refined.");
        Debug.Assert(!quadtree.NodesToRender.Contains(this), "Refining selected node! " + Level + " " + Quadrant.ToString() + " | SelCount: " + quadtree.SelectionCount);

        /// TODO: Use node pool
        children[(int)NodeQuadrant.TopLeft] = quadtree.NodePool.GetNode(); // new QuadtreeNode(quadtree);
        children[(int)NodeQuadrant.TopRight] = quadtree.NodePool.GetNode(); // new QuadtreeNode(quadtree);
        children[(int)NodeQuadrant.BottomLeft] = quadtree.NodePool.GetNode(); // new QuadtreeNode(quadtree);
        children[(int)NodeQuadrant.BottomRight] = quadtree.NodePool.GetNode(); // new QuadtreeNode(quadtree);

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

        /// Release if not null
        TL?.Release();
        TR?.Release();
        BL?.Release();
        BR?.Release();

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
        HeightmapPage?.Release();
        HeightmapPage = null;
        IsHeightmapLoaded = false;
        IsSelected = false;
        IsInitiliazed = false;

        quadtree.NodePool.ReleaseNode(this);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="node"></param>
    public void DebugWithGizmos()
    {
        Color c = Utils.ColorCycle(Level);

        if (IsSelected && quadtree.DebugSelected)
        {
            Gizmos.color = new Color(c.r, c.g, c.b, 0.5f);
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
    void CalculateNodeInfo(QuadtreeNode parent, NodeQuadrant quadrant, int level)
    {
        Debug.Assert((parent != null && quadrant != NodeQuadrant.Root) || (parent == null && quadrant == NodeQuadrant.Root));

        int rasterLODLevel = quadtree.LastLODLevel - level;
        int nodeRasterSizeAtLevel = quadtree.NodeGridSize * (int)Mathf.Pow(2f, rasterLODLevel);

        RasterSize = new Vector2Int(nodeRasterSizeAtLevel, nodeRasterSizeAtLevel);

        MinHeight = (float)quadtree.Terrain.MinHeight;
        MaxHeight = (float)quadtree.Terrain.MaxHeight;

        Vector3 size;
        Vector3 offset;

        if (parent != null)
        {
            offset = parent.Bounds.size / 4f;
            size = parent.Bounds.size / 2f;
            size.y = NodeHeight;
        }
        else
        {
            size = quadtree.Terrain.TerrainWorldSize.ToVector3();
            offset = size / 2f + quadtree.Terrain.QuadtreeWorldOffset.ToVector3(); /// center
            offset.y = MinHeight;
        }

        switch (quadrant)
        {
            case NodeQuadrant.Root:
                Bounds = new Bounds(offset, size);
                RasterPosition = Vector2Int.zero;
                break;

            case NodeQuadrant.TopLeft:
                Bounds = new Bounds(parent.Bounds.center + new Vector3(-offset.x, 0f, offset.z), size);
                RasterPosition = parent.RasterPosition;
                break;

            case NodeQuadrant.TopRight:
                Bounds = new Bounds(parent.Bounds.center + new Vector3(offset.x, 0f, offset.z), size);
                RasterPosition = parent.RasterPosition + new Vector2Int(nodeRasterSizeAtLevel, 0);
                break;

            case NodeQuadrant.BottomLeft:
                Bounds = new Bounds(parent.Bounds.center + new Vector3(-offset.x, 0f, -offset.z), size);
                RasterPosition = parent.RasterPosition + new Vector2Int(0, nodeRasterSizeAtLevel);
                break;

            case NodeQuadrant.BottomRight:
                Bounds = new Bounds(parent.Bounds.center + new Vector3(offset.x, 0f, -offset.z), size);
                RasterPosition = parent.RasterPosition + new Vector2Int(nodeRasterSizeAtLevel, nodeRasterSizeAtLevel);
                break;

            default:
                Bounds = new Bounds();
                RasterPosition = Vector2Int.zero;
                break;
        }

        BlockID = new Vector2Int(RasterPosition.x / RasterSize.x, RasterPosition.y / RasterSize.y);
        ivec2 blockCount = quadtree.Terrain.HeightmapLoader.Reader.gpmAttribs.blockCountAtOverview[rasterLODLevel];
        IsInsideRasterBounds = (BlockID.x < blockCount.x && BlockID.y < blockCount.y);
        //Debug.Assert(IsInsideRasterBounds, "BlockID outside raster bounds! (" + BlockID + " | [" + blockCount + "]) " + Quadrant.ToString());
    }

    public void UpdateMinMaxHeight(float min, float max)
    {
        //Debug.Log("OldHeight: " + NodeHeight + " Min: " + MinHeight);

        MinHeight = min;
        MaxHeight = max;

        //Debug.Log("NewHeight: " + NodeHeight + " Min: " + MinHeight);

        Vector3 center = Bounds.center;
        Vector3 size = Bounds.size;
        size.y = NodeHeight;
        center.y = MinHeight + (size.y / 2f) + quadtree.YOffset;

        Bounds = new Bounds(center, size);
    }

    //void CalculateNodeRasterInfo(QuadtreeNode parent, NodeQuadrant quadrant, int rasterLODLevel)
    //{
    //    Debug.Assert((parent != null && quadrant != NodeQuadrant.Root) || (parent == null && quadrant == NodeQuadrant.Root));

    //    int nodeRasterSizeAtLevel = quadtree.NodeGridSize * (int)Mathf.Pow(2f, rasterLODLevel);

    //    RasterSize = new Vector2Int(nodeRasterSizeAtLevel, nodeRasterSizeAtLevel);

    //    switch (quadrant)
    //    {
    //        case NodeQuadrant.Root:
    //            RasterPosition = Vector2Int.zero;
    //            break;

    //        case NodeQuadrant.TopLeft:
    //            RasterPosition = parent.RasterPosition;
    //            break;

    //        case NodeQuadrant.TopRight:
    //            RasterPosition = parent.RasterPosition + new Vector2Int(nodeRasterSizeAtLevel, 0);
    //            break;

    //        case NodeQuadrant.BottomLeft:
    //            RasterPosition = parent.RasterPosition + new Vector2Int(0, nodeRasterSizeAtLevel);
    //            break;

    //        case NodeQuadrant.BottomRight:
    //            RasterPosition = parent.RasterPosition + new Vector2Int(nodeRasterSizeAtLevel, nodeRasterSizeAtLevel);
    //            break;

    //        default:
    //            RasterPosition = Vector2Int.zero;
    //            break;
    //    }

    //    BlockID = new Vector2Int(RasterPosition.x / RasterSize.x, RasterPosition.y / RasterSize.y);

    //    ivec2 blockCount = quadtree.Terrain.HeightmapLoader.Reader.gpmAttribs.blockCountAtOverview[rasterLODLevel];
    //    Debug.Assert(BlockID.x < blockCount.x && BlockID.y < blockCount.y, "BlockID outside raster bounds! (" + BlockID + " | [" + blockCount + "]");
    //}

    //public RenderDescriptor GetDescriptor()
    //{
    //    return new RenderDescriptor(Position, Size.x, HeightmapPage.TL, HeightmapPage.Size);
    //}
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
    //private List<QuadtreeNode> unused;

    private TerrainQuadtree quadtree;
    private int resizeValue;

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
        //unused = new List<QuadtreeNode>(initialCapacity);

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
        //Debug.Log("Resizing the QuadtreeNodePool (" + (NodeCount + resizeValue) + ").");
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