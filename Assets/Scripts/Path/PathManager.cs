using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

[RequireComponent(typeof(PathEditor))]
public class PathManager : MonoBehaviour
{
    public KeyCode createPath = KeyCode.F3;
    public KeyCode clearPaths = KeyCode.F5;
    public float smoothness = 0.5f;

    public List<GenericBezierSpline> paths = new List<GenericBezierSpline>();

    private PathEditor pathEditor;

    private void Start()
    {
        pathEditor = GetComponent<PathEditor>();

        pathEditor.OnAction += HandleAction;
        pathEditor.OnPathCreated += (GenericBezierSpline p) => { if (p.vertexList.Count > 0) paths.Add(p); }; /// Add new path.
        pathEditor.OnPathEdited += (GenericBezierSpline p) => { if (p.vertexList.Count == 0) paths.Remove(p); }; /// Remove edited path with no vertices.
    }

    private void Update()
    {
        if (Input.GetKeyUp(createPath))
        {
            pathEditor.CreatePathCubic3D(smoothness, GeometricContinuity.G1);
        }

        if (Input.GetKeyUp(clearPaths))
        {
            paths.Clear();
        }
    }

    private void OnRenderObject()
    {
        foreach (GenericBezierSpline p in paths)
        {
            p.Render();
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(500, 10, 300, 150), GUI.skin.textField);
        pathEditor.DrawGUI();
        GUILayout.EndArea();
    }

    private void HandleAction(GenericBezierSpline path, PathEditor.Mode mode, PathEditor.Action action)
    {
        Debug.Log("Handle action!");
    }

    /*
    public int measurementIterations = 1;
    [Space]

    public Vector3 offset;
    [Space]
    [Range(1, 256)] public int hashDim;
    public Vector2 hashSize;
    [Range(0f, 100f)] public float pointHashRadius = 10f;

    [Header("Points")]
    public Color pointColor = Color.gray;
    [Range(0.05f, 20f)] public float pointSize = 1f;

    [Header("Lines")]
    public Vector3 lineOffset;
    [Range(2, 512)] public int bezierPatchLUTSize = 20;
    [Range(2, 512)] public int refinementSteps = 10;
    public bool differentColorPerPatch = true;
    public bool showPolygonLine = true;
    public bool showBezierCurve = true;
    public bool lineDepthTest = true;
    public bool closeLoop = true;
    public bool showBoundingBox = true;
    public Color polyLineColor = Color.blue;
    public Color bezierPathColor = Color.green;
    public Color boundsColor = Color.white;

    [Header("Keys")]
    public KeyCode addPointToEndKey = KeyCode.LeftControl;
    public KeyCode removeLastPointKey = KeyCode.LeftAlt;
    public KeyCode modifierKey = KeyCode.LeftShift; /// addToMiddle / removeClosest
    [Space]
    public KeyCode clearAllKey = KeyCode.F5;
    [Space]
    public KeyCode polyLineToggleKey = KeyCode.P;
    public KeyCode boundsToggleKey = KeyCode.B;

    [Range(0f, 1f)]
    public float curveSmoothness = 0.2f;

    public List<Vector3> PointsList { get; private set; }

    public List<Vector3> BezierCurvePoints { get; private set; }

    public List<Vector4> BezierLUTPoints { get; private set; }

    public List<Vector2Int> BezierLUTHash { get; private set; }

    public List<int> BezierLUTIndices { get; private set; }

    //public ComputeBuffer Points2DBuffer
    //{
    //    get
    //    {
    //        if (PointsList.Count == 0)
    //            return m_Points2DBuffer;

    //        if (m_Points2DBuffer == null || m_Points2DBuffer.count != PointsList.Count)
    //        {
    //            m_Points2DBuffer?.Release();
    //            m_Points2DBuffer = new ComputeBuffer(PointsList.Count, 2 * sizeof(float));
    //        }

    //        List<Vector2> pointsList2D = PointsList.ConvertAll(p => new Vector2(p.x, p.z));
    //        m_Points2DBuffer.SetData(pointsList2D);

    //        return m_Points2DBuffer;
    //    }
    //}

    public ComputeBuffer BezierPointsBuffer
    {
        get
        {
            if (BezierCurvePoints.Count < 4) return null;

            /// Allocate/resize the Compute Buffer
            if (m_BezierPointsBuffer == null || m_BezierPointsBuffer.count != BezierCurvePoints.Count)
            {
                m_BezierPointsBuffer?.Release();
                m_BezierPointsBuffer = new ComputeBuffer(BezierCurvePoints.Count, 3 * sizeof(float));
            }

            m_BezierPointsBuffer.SetData(BezierCurvePoints);
            return m_BezierPointsBuffer;
        }
    }

    public ComputeBuffer BezierLUTBuffer
    {
        get
        {
            if (BezierCurvePoints.Count < 4) return null;

            /// Allocate/resize the Compute Buffer
            if (m_BezierLUTBuffer == null || m_BezierLUTBuffer.count != BezierLUTPoints.Count)
            {
                m_BezierLUTBuffer?.Release();
                m_BezierLUTBuffer = new ComputeBuffer(BezierLUTPoints.Count, 4 * sizeof(float));
            }

            m_BezierLUTBuffer.SetData(BezierLUTPoints);
            return m_BezierLUTBuffer;
        }
    }

    public ComputeBuffer LUTHashBuffer
    {
        get
        {
            if (BezierCurvePoints.Count < 4) return null;

            /// Allocate/resize the Compute Buffer
            if (m_LUTHashBuffer == null || m_LUTHashBuffer.count != BezierLUTHash.Count)
            {
                m_LUTHashBuffer?.Release();
                m_LUTHashBuffer = new ComputeBuffer(BezierLUTHash.Count, 2 * sizeof(int));
            }

            m_LUTHashBuffer.SetData(BezierLUTHash);
            return m_LUTHashBuffer;
        }
    }

    public ComputeBuffer LUTIndicesBuffer
    {
        get
        {
            if (BezierCurvePoints.Count < 4) return null;

            /// Allocate/resize the Compute Buffer
            if (m_LUTIndicesBuffer == null || m_LUTIndicesBuffer.count != BezierLUTIndices.Count)
            {
                m_LUTIndicesBuffer?.Release();
                m_LUTIndicesBuffer = new ComputeBuffer(BezierLUTIndices.Count, sizeof(int));
            }

            m_LUTIndicesBuffer.SetData(BezierLUTIndices);
            return m_LUTIndicesBuffer;
        }
    }

    //private ComputeBuffer m_Points2DBuffer;
    private ComputeBuffer m_BezierPointsBuffer;
    private ComputeBuffer m_BezierLUTBuffer;
    private ComputeBuffer m_LUTHashBuffer;
    private ComputeBuffer m_LUTIndicesBuffer;

    private Dictionary<Vector3, GameObject> pointsObjects;
    private Material pointMaterial;
    private Material polyLineMaterial;
    private Material bezierPathMaterial;
    private Material boundsMaterial;
    private GameObject pointsParent;
    private GameObject pointPrefab;
    private Bounds boundingBox;

    private WorldPositionSampler posSampler;

    private bool modifier;
    private bool addToEnd;
    private bool addToMiddle;
    private bool removeLast;
    private bool removeClosest;

    private bool isInitialized = false;

    public UnityEngine.Events.UnityAction OnPointsListChanged { get; set; }
    public UnityEngine.Events.UnityAction OnBezierUpdated { get; set; }

    public void Initialize(Vector2 hashSize)
    {
        this.hashSize = hashSize;

        CreateLineMaterial(out polyLineMaterial, polyLineColor);
        CreateLineMaterial(out bezierPathMaterial, bezierPathColor);
        CreateLineMaterial(out boundsMaterial, boundsColor);
        CreatePointMaterial(out pointMaterial, pointColor);

        boundingBox = new Bounds(Vector3.zero, Vector3.zero);
        PointsList = new List<Vector3>();
        BezierCurvePoints = new List<Vector3>();
        BezierLUTPoints = new List<Vector4>();
        BezierLUTHash = new List<Vector2Int>();
        BezierLUTIndices = new List<int>();
        pointsObjects = new Dictionary<Vector3, GameObject>();
        pointsParent = new GameObject("Points");
        posSampler = GetComponent<WorldPositionSampler>();

        pointPrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pointPrefab.transform.localScale = new Vector3(pointSize, pointSize, pointSize);
        pointPrefab.transform.parent = pointsParent.transform;
        pointPrefab.GetComponent<MeshRenderer>().material = pointMaterial;
        pointPrefab.SetActive(false);

        OnPointsListChanged += UpdateBezierCurvePoints;

        isInitialized = true;
    }

    void Update()
    {
        UpdateKeyboardInput();

        /// Add/Remove points
        if (Input.GetKeyUp(KeyCode.Mouse0))
        {
            if (addToMiddle)
            {
                InsertPointInTheClosestSegment();
            }
            else if (addToEnd)
            {
                AppendPointToTheEnd();
            }
            else if (removeClosest)
            {
                RemoveClosestPoint();
            }
            else if (removeLast)
            {
                RemoveLastPoint();
            }
        }

        if (Input.GetKeyUp(clearAllKey))
        {
            ClearAll();
        }

        /// Toggles
        if (Input.GetKeyUp(polyLineToggleKey))
        {
            showPolygonLine = !showPolygonLine;
        }

        if (Input.GetKeyUp(boundsToggleKey))
        {
            showBoundingBox = !showBoundingBox;
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying && isInitialized)
        {
            refinementSteps -= refinementSteps % 2;
            pointMaterial.color = pointColor;
            polyLineMaterial.color = polyLineColor;
            bezierPathMaterial.color = bezierPathColor;
            boundsMaterial.color = boundsColor;
            polyLineMaterial.SetInt("_ZTest",
                lineDepthTest ? (int)UnityEngine.Rendering.CompareFunction.LessEqual : (int)UnityEngine.Rendering.CompareFunction.Disabled);
            bezierPathMaterial.SetInt("_ZTest",
                lineDepthTest ? (int)UnityEngine.Rendering.CompareFunction.LessEqual : (int)UnityEngine.Rendering.CompareFunction.Disabled);

            pointPrefab.transform.localScale = new Vector3(pointSize, pointSize, pointSize);
            foreach (GameObject g in pointsObjects.Values)
            {
                g.transform.localScale = new Vector3(pointSize, pointSize, pointSize);
            }

            UpdateBezierCurvePoints();
        }
    }

    private void OnApplicationQuit()
    {
        ReleaseBezierData();
    }

    private void OnRenderObject()
    {
        if (PointsList.Count == 0)
        {
            return;
        }

        UpdateBounds();

        GL.PushMatrix();
        GL.MultMatrix(pointsParent.transform.localToWorldMatrix);

        if (showBoundingBox)
        {
            DrawBounds(boundingBox);
        }

        if (showPolygonLine)
        {
            DrawPolygon(PointsList, closeLoop);
        }

        if (showBezierCurve)
        {
            DrawBezier(BezierCurvePoints, 25);
        }

        GL.PopMatrix();
    }

    #region GUI
    private new string guiText = "";

    private void OnGUI()
    {
        UpdateGUIText();
        GUI.Box(new Rect(440, 10, 250, 30), guiText);
    }

    private void UpdateGUIText()
    {
        guiText = "";

        bool any = addToEnd || addToMiddle || removeLast || removeClosest;

        if (any)
        {
            guiText = "Click to ";
            guiText += addToMiddle ? "INSERT a point" : addToEnd ? "APPEND a point" : "";
            guiText += removeClosest ? "REMOVE the CLOSEST point" : removeLast ? "REMOVE the LAST point" : "";
        }
    }
    #endregion

    #region Utils
    void ReleaseBezierData()
    {
        BezierCurvePoints.Clear();
        BezierLUTPoints.Clear();
        BezierLUTHash.Clear();
        BezierLUTIndices.Clear();

        m_BezierPointsBuffer?.Release();
        m_BezierLUTBuffer?.Release();
        m_LUTHashBuffer?.Release();
        m_LUTIndicesBuffer?.Release();

        m_BezierPointsBuffer = null;
        m_BezierLUTBuffer = null;
        m_LUTHashBuffer = null;
        m_LUTIndicesBuffer = null;
    }

    private void UpdateKeyboardInput()
    {
        modifier = Input.GetKey(modifierKey);
        addToEnd = Input.GetKey(addPointToEndKey);
        addToMiddle = addToEnd && modifier;
        removeLast = !addToEnd && Input.GetKey(removeLastPointKey);
        removeClosest = removeLast && modifier;
    }

    private void CreateLineMaterial(out Material mat, Color color)
    {
        mat = new Material(Shader.Find("Hidden/Internal-Colored"));
        mat.color = color;
        mat.hideFlags = HideFlags.HideAndDontSave;
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        mat.SetInt("_ZWrite", 0);
        mat.SetInt("_ZTest",
                lineDepthTest ? (int)UnityEngine.Rendering.CompareFunction.LessEqual : (int)UnityEngine.Rendering.CompareFunction.Disabled);
    }

    private void CreatePointMaterial(out Material mat, Color color)
    {
        mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.hideFlags = HideFlags.HideAndDontSave;
    }

    private void UpdateBounds()
    {
        if (PointsList.Count == 0)
        {
            boundingBox.SetMinMax(Vector3.zero, Vector3.zero);
        }

        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;

        foreach (Vector3 point in PointsList)
        {
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }

        boundingBox.SetMinMax(min, max);
    }

    private int GetClosestPoint(Vector3 point)
    {
        if (PointsList.Count == 0)
        {
            return -1;
        }

        int pointIndex = 0;
        float closestDistance = Vector3.Distance(PointsList[pointIndex], point);

        for (int i = 1; i < PointsList.Count; i++)
        {
            float currentDistance = Vector3.Distance(PointsList[i], point);

            if (currentDistance < closestDistance)
            {
                closestDistance = currentDistance;
                pointIndex = i;
            }
        }

        return pointIndex;
    }
    #endregion

    #region Add/Remove
    private void AppendPointToTheEnd()
    {
        Vector3 point = posSampler.SampleCursorPosition();
        AddPoint(point);
    }

    private void InsertPointInTheClosestSegment()
    {
        if (PointsList.Count < 2)
        {
            Debug.LogError("No line segment to append to. The points list must have at least 2 points.");
            return;
        }

        Vector3 point = posSampler.SampleCursorPosition();

        if (PointsList.Count == 2) /// Only one line segment exists
        {
            AddPoint(point, 1);
            return;
        }

        int index = GetClosestPoint(point);
        int prevIndex = index == 0 ? 0 : index == (PointsList.Count - 1) ? index - 2 : index - 1;
        int nextIndex = Mathf.Min(prevIndex + 2, PointsList.Count - 1);

        index = prevIndex + 1;

        Vector3 lineA = PointsList[index] - PointsList[prevIndex];
        Vector3 lineB = PointsList[nextIndex] - PointsList[index];
        Plane dividingPlane = new Plane(lineA + lineB, PointsList[index]);

        if (dividingPlane.GetSide(point))
        {
            AddPoint(point, nextIndex);
        }
        else
        {
            AddPoint(point, index);
        }
    }

    private void AddPoint(Vector3 point, int index = -1)
    {
        if (pointsObjects.ContainsKey(point))
        {
            Debug.LogWarning("Point already in the list.");
            return;
        }

        if (index >= 0)
        {
            PointsList.Insert(Mathf.Clamp(index, 0, PointsList.Count - 1), point);
        }
        else
        {
            PointsList.Add(point);
        }

        GameObject pointObject = Instantiate(pointPrefab, point, Quaternion.identity, pointsParent.transform);
        pointObject.SetActive(true);
        pointsObjects.Add(point, pointObject);

        OnPointsListChanged?.Invoke();
    }

    private void RemoveLastPoint()
    {
        RemovePoint(PointsList.Count - 1);
    }

    private void RemoveClosestPoint()
    {
        Vector3 point = posSampler.SampleCursorPosition();
        int index = GetClosestPoint(point);
        RemovePoint(index);
    }

    private void RemovePoint(int index)
    {
        if (PointsList.Count == 0)
        {
            Debug.LogWarning("Can't remove from an empty list.");
            return;
        }

        if (index < 0 || index > (PointsList.Count - 1))
        {
            Debug.LogError("Invalid index (" + index + " / " + (PointsList.Count - 1) + ")");
            return;
        }

        Vector3 p = PointsList[index];
        Destroy(pointsObjects[p].gameObject);
        pointsObjects.Remove(p);
        PointsList.RemoveAt(index);

        OnPointsListChanged?.Invoke();
    }
    #endregion

    private void UpdateBezierCurvePoints()
    {
        ReleaseBezierData();

        if (PointsList == null || PointsList.Count < 2)
        {
            Debug.LogWarning("Points list too small (" + PointsList?.Count + ")");
            OnBezierUpdated?.Invoke();
            return;
        }

        int pointsCount = (PointsList.Count - 1) * 3 + 1; /// Anchors and handles (all control points)
        int patchesCount = (PointsList.Count - 1);
        int lutCount = patchesCount * bezierPatchLUTSize + 1;


        System.Diagnostics.Stopwatch bezSW = new System.Diagnostics.Stopwatch();
        System.Diagnostics.Stopwatch lutSW = new System.Diagnostics.Stopwatch();
        System.Diagnostics.Stopwatch hashSW = new System.Diagnostics.Stopwatch();


        for (int it = 0; it < measurementIterations; it++)
        {
            /// Bezier Points
            BezierCurvePoints.Clear();
            BezierCurvePoints.Capacity = pointsCount;

            bezSW.Start();
            for (int i = 0; i < PointsList.Count; i++)
            {
                GetPrevAndNext(i, out Vector3 prevDir, out float prevDistance, out Vector3 nextDir, out float nextDistance);

                Vector3 handlesDir = (prevDir * prevDistance + nextDir * nextDistance).normalized;
                Vector3 prevHandle = PointsList[i] - handlesDir * prevDistance * curveSmoothness * 0.5f;
                Vector3 nextHandle = PointsList[i] + handlesDir * nextDistance * curveSmoothness * 0.5f;

                if (i > 0) BezierCurvePoints.Add(prevHandle + offset);

                BezierCurvePoints.Add(PointsList[i] + offset);

                if (i < (PointsList.Count - 1)) BezierCurvePoints.Add(nextHandle + offset);
            }
            bezSW.Stop();

            {
                lutSW.Start();
                /// LUT
                BezierLUTPoints.Clear();
                BezierLUTPoints.Capacity = lutCount;
                for (int i = 0; i < patchesCount; i++)
                {
                    Vector3 p0 = BezierCurvePoints[i * 3];
                    Vector3 p1 = BezierCurvePoints[i * 3 + 1];
                    Vector3 p2 = BezierCurvePoints[i * 3 + 2];
                    Vector3 p3 = BezierCurvePoints[i * 3 + 3];

                    System.Action<Vector3, float> AddToLUT = (Vector3 p, float t) => BezierLUTPoints.Add(new Vector4(p.x, p.y, p.z, t));

                    AddToLUT(p0, 0);

                    for (int j = 1; j < bezierPatchLUTSize; j++)
                    {
                        float t = (float)j / bezierPatchLUTSize;
                        Vector3 lutPoint = EvaluateBezierPoint(p0, p1, p2, p3, t);
                        AddToLUT(lutPoint, t);
                    }

                    if (i == (patchesCount - 1)) /// Last patch
                    {
                        AddToLUT(p3, 1);
                    }
                }
                lutSW.Stop();

                /// LUT Hash
                List<int>[,] auxHash = new List<int>[hashDim, hashDim];
                Vector2 hashCellSize = hashSize / hashDim;
                Rect box = new Rect(0, 0, hashCellSize.x, hashCellSize.y);

                hashSW.Start();
                for (int i = 0; i < hashDim; i++) /// Rows
                {
                    for (int j = 0; j < hashDim; j++) /// Cols
                    {
                        auxHash[i, j] = new List<int>();
                        box.position = new Vector2(j * hashCellSize.x, i * hashCellSize.y);

                        for (int k = 0; k < BezierLUTPoints.Count; k++)
                        {
                            Vector2 p = new Vector2(BezierLUTPoints[k].x, BezierLUTPoints[k].z);
                            if (BoxIntersectsCircle(box, p, pointHashRadius))
                            {
                                auxHash[i, j].Add(k);
                            }
                        }
                    }
                }

                BezierLUTHash.Clear();
                BezierLUTIndices.Clear();
                int index = 0;
                for (int i = 0; i < hashDim; i++) /// Rows
                {
                    for (int j = 0; j < hashDim; j++) /// Cols
                    {
                        int count = auxHash[i, j].Count;
                        BezierLUTHash.Add(new Vector2Int(index, count));
                        BezierLUTIndices.AddRange(auxHash[i, j]);
                        index += count;
                    }
                }
                hashSW.Stop();
                Debug.Assert(index == BezierLUTIndices.Count, "Error on LUT indices!");
            }
        }

        Debug.Log("Bézier time: " + bezSW.ElapsedMilliseconds + "ms" + " || Avg time: " + ((double)bezSW.ElapsedMilliseconds / measurementIterations).ToString("F6") + " || Points: " + BezierCurvePoints.Count);
        Debug.Log("LUT time: " + lutSW.ElapsedMilliseconds + "ms" + " || Avg time: " + ((double)lutSW.ElapsedMilliseconds / measurementIterations).ToString("F6") + " || Points: " + BezierLUTPoints.Count);
        Debug.Log("Hash time: " + hashSW.ElapsedMilliseconds + "ms" + " || Avg time: " + ((double)hashSW.ElapsedMilliseconds / measurementIterations).ToString("F6") + " || Pivots: " + BezierLUTHash.Count + " || Hash Table: " + BezierLUTIndices.Count);

        Debug.Assert(BezierLUTPoints.Count == lutCount, "Error on LUT count! " + BezierLUTPoints.Count + " | " + lutCount);

        //Debug.Log("Bezier curve updated (" + BezierCurvePoints.Count + " | " + BezierLUTPoints.Count + ")");

        OnBezierUpdated?.Invoke();
    }

    private void GetPrevAndNext(int index, out Vector3 prevDir, out float prevDistance, out Vector3 nextDir, out float nextDistance)
    {
        Vector3 currPoint = PointsList[index];

        /// Previous
        Vector3 prevPoint;
        if (index > 0)
        {
            prevPoint = PointsList[index - 1];
        }
        else
        {
            Vector3 dir = PointsList[index + 1] - currPoint;
            dir.y = 0;
            prevPoint = currPoint - dir.normalized;
        }

        prevDir = currPoint - prevPoint;
        prevDistance = prevDir.magnitude;
        prevDir.Normalize();

        /// Next
        Vector3 nextPoint;
        if (index < (PointsList.Count - 1))
        {
            nextPoint = PointsList[index + 1];
        }
        else
        {
            Vector3 dir = PointsList[index - 1] - currPoint;
            dir.y = 0;
            nextPoint = currPoint - dir.normalized;
        }

        nextDir = nextPoint - currPoint;
        nextDistance = nextDir.magnitude;
        nextDir.Normalize();
    }

    private bool BoxIntersectsCircle(Rect box, Vector2 circleCenter, float circleRadius)
    {
        float dx = circleCenter.x - Mathf.Clamp(circleCenter.x, box.xMin, box.xMax);
        float dy = circleCenter.y - Mathf.Clamp(circleCenter.y, box.yMin, box.yMax);
        return (dx * dx + dy * dy) <= (circleRadius * circleRadius);
    }

    private void ClearAll()
    {
        foreach (GameObject g in pointsObjects.Values)
        {
            Destroy(g);
        }
        pointsObjects.Clear();
        PointsList.Clear();
        OnPointsListChanged?.Invoke();
    }

    private void DrawPolygon(List<Vector3> polygon, bool closeLoop = true)
    {
        polyLineMaterial.SetPass(0);
        GL.Begin(GL.LINE_STRIP);
        int count = polygon.Count;
        for (int i = 0; i < count; i++)
        {
            GL.Vertex(polygon[i]);
        }
        if (closeLoop) GL.Vertex(polygon.First());
        GL.End();
    }

    private void DrawBezier(List<Vector3> points, int steps = 20)
    {
        if (points.Count < 4) return;

        /// Draw patches
        for (int i = 0; i < (points.Count - 3); i += 3)
        {
            Color patchColor = differentColorPerPatch ? TerrainUtils.ColorCycle(i) : bezierPathColor;
            DrawBezierPatch(points[i], points[i + 1], points[i + 2], points[i + 3], steps, patchColor);
        }
    }

    private void DrawBezierPatch(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int steps, Color color)
    {
        bezierPathMaterial.color = color;
        bezierPathMaterial.SetPass(0);

        GL.Begin(GL.LINE_STRIP);
        for (int j = 0; j <= steps; j++)
        {
            float t = (float)j / steps;
            GL.Vertex(EvaluateBezierPoint(p0, p1, p2, p3, t) + lineOffset);
        }
        GL.End();
    }

    public static Vector3 EvaluateBezierPoint(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float c = (1f - t);
        return
            c * c * c * p0 + /// (1 - t)^3
            3 * t * c * c * p1 + /// 3t * (1 - t)^2
            3 * t * t * c * p2 + /// 3t^2 * (1 - t)
            t * t * t * p3;  /// t^3
    }

    private void DrawBounds(Bounds bounds)
    {
        Vector3 utl = new Vector3(bounds.min.x, bounds.max.y, bounds.max.z);
        Vector3 utr = new Vector3(bounds.max.x, bounds.max.y, bounds.max.z);
        Vector3 ubl = new Vector3(bounds.min.x, bounds.max.y, bounds.min.z);
        Vector3 ubr = new Vector3(bounds.max.x, bounds.max.y, bounds.min.z);

        Vector3 ltl = new Vector3(bounds.min.x, bounds.min.y, bounds.max.z);
        Vector3 ltr = new Vector3(bounds.max.x, bounds.min.y, bounds.max.z);
        Vector3 lbl = new Vector3(bounds.min.x, bounds.min.y, bounds.min.z);
        Vector3 lbr = new Vector3(bounds.max.x, bounds.min.y, bounds.min.z);

        boundsMaterial.SetPass(0);

        DrawRect(utl, utr, ubr, ubl);
        DrawRect(utl, utr, ltr, ltl);
        DrawRect(lbl, lbr, ubr, ubl);
        DrawRect(lbl, lbr, ltr, ltl);
        DrawRect(ubr, utr, ltr, lbr);
        DrawRect(ubl, utl, ltl, lbl);
    }

    private void DrawRect(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        GL.Begin(GL.LINES);
        GL.Vertex(p0);
        GL.Vertex(p1);
        GL.Vertex(p1);
        GL.Vertex(p2);
        GL.Vertex(p2);
        GL.Vertex(p3);
        GL.Vertex(p3);
        GL.Vertex(p0);
        GL.End();
    }

    public void SavePath()
    {
        if (PointsList == null || PointsList.Count == 0) return;

        string path = @"D:\SavedPath.json";

        JsonSerializerSettings settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All, Formatting = Formatting.Indented };
        string jsonFile = JsonConvert.SerializeObject(PointsList, settings);

        try
        {
            System.IO.File.WriteAllText(path, jsonFile);
            Debug.Log("Path saved to " + path + " | points count: " + PointsList.Count);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error while saving path to " + path + " | " + e.Message);
        }
    }

    public void LoadPath()
    {
        string path = @"D:\SavedPath.json";

        try
        {
            string jsonFile = System.IO.File.ReadAllText(path);
            JsonSerializerSettings settings = new JsonSerializerSettings { TypeNameHandling = TypeNameHandling.All, Formatting = Formatting.Indented };
            ClearAll();
            JsonConvert.DeserializeObject<List<Vector3>>(jsonFile, settings).ForEach(p => AddPoint(p));
            //PointsList.AddRange(JsonConvert.DeserializeObject<List<Vector3>>(jsonFile, settings));
            OnPointsListChanged?.Invoke();
            Debug.Log("Path loaded from " + path + " | points count: " + PointsList.Count);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error while loading path from " + path + " | " + e.Message);
        }
    }

    //private float Determinant(Vector3 a, Vector3 b, Vector3 c)
    //{
    //    return
    //        a.x * b.y * c.z + a.y * b.z * c.x + a.z * b.x * c.y
    //      - a.z * b.y * c.x - a.y * b.x * c.z - a.z * b.y * c.x;
    //}
}
*/
}

#if UNITY_EDITOR
[CustomEditor(typeof(PathManager))]
public class PathManagerEditor : Editor
{
    private PathManager pathManager;
    private bool foldout;

    private void OnEnable()
    {
        pathManager = target as PathManager;
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        /// GUIStyle bold = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

        {   /// Stored Paths
            EditorGUILayout.Space();
            foldout = EditorGUILayout.Foldout(foldout, "Paths (" + pathManager.paths.Count + ")", true);
            for (int i = 0; foldout && i < pathManager.paths.Count; i++)
            {
                GenericBezierSpline s = pathManager.paths[i];
                EditorGUI.indentLevel++;
                s.isActive = EditorGUILayout.Toggle("Path " + i.ToString(), s.isActive);
                EditorGUI.indentLevel--;
                GUI.enabled = s.isActive;
                EditorUtils.DoPathLayout(pathManager.paths[i]);
                EditorGUILayout.Space();
                GUI.enabled = true;
            }
        }
    }
}
#endif