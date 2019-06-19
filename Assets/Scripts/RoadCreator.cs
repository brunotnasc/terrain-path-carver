using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

[RequireComponent(typeof(Camera))]
public class RoadCreator : MonoBehaviour
{
    //[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    //public struct BezierPatch
    //{
    //    public Vector2 a, b, c, d;

    //    public BezierPatch(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    //    {
    //        this.a = a;
    //        this.b = b;
    //        this.c = c;
    //        this.d = d;
    //    }
    //}

    [Header("Points")]
    public Color pointColor = Color.gray;
    [Range(0.05f, 20f)] public float pointSize = 1f;

    [Header("Lines")]
    public bool showPolygonLine = true;
    public bool lineDepthTest = true;
    public bool closeLoop = true;
    public bool showBoundingBox = true;
    public Color polyLineColor = Color.blue;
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
    public float verticalSmoothness = 0.2f;

    public List<Vector3> PointsList { get; private set; }

    public List<Vector3> BezierCurvePoints { get; private set; }
    //public int PatchCount { get { return Mathf.Max((BezierCurvePoints.Count - 1) / 3, 0); } }

    public ComputeBuffer Points2DBuffer
    {
        get
        {
            if (PointsList.Count == 0)
                return m_Points2DBuffer;

            if (m_Points2DBuffer == null || m_Points2DBuffer.count != PointsList.Count)
            {
                m_Points2DBuffer?.Release();
                m_Points2DBuffer = new ComputeBuffer(PointsList.Count, 2 * sizeof(float));
            }

            List<Vector2> pointsList2D = PointsList.ConvertAll(p => new Vector2(p.x, p.z));
            m_Points2DBuffer.SetData(pointsList2D);

            return m_Points2DBuffer;
        }
    }

    public ComputeBuffer BezierPointsBuffer
    {
        get
        {
            /// Not one complete patch
            if (BezierCurvePoints.Count < 4)
            {
                Debug.Log("Less than 4. " + BezierCurvePoints.Count);
                return m_Bezier2DBuffer;
            }

            /// Check the lists sizes
            //Debug.Assert(BezierCurvePoints.Count == ((PointsList.Count - 1) * 3 + 1));
            //Debug.Assert(PatchCount == (PointsList.Count - 1));


            /// Allocate/resize the Compute Buffer
            if (m_Bezier2DBuffer == null || m_Bezier2DBuffer.count != BezierCurvePoints.Count)
            {
                m_Bezier2DBuffer?.Release();
                m_Bezier2DBuffer = new ComputeBuffer(BezierCurvePoints.Count, 3 * sizeof(float));
            }

            m_Bezier2DBuffer.SetData(BezierCurvePoints);
            //Debug.Log("Bezier data set (" + BezierCurvePoints.Count + ")");

            /// Convert 3D points to 2D space; normalizes the distance (x axis) and keeps the height (y axis)
            //List<Vector2> bezierPoints2D = new List<Vector2>(BezierCurvePoints.Count);
            //bezierPoints2D.Add(new Vector2(0, BezierCurvePoints[0].y));
            //Vector2 minMaxHeight = new Vector2(BezierCurvePoints[0].y, BezierCurvePoints[0].y);

            //for (int i = 1; i < BezierCurvePoints.Count; i++)
            //{
            //    Vector2 a = new Vector2(BezierCurvePoints[i - 1].x, BezierCurvePoints[i - 1].z);
            //    Vector2 b = new Vector2(BezierCurvePoints[i].x, BezierCurvePoints[i].z);
            //    float distance2D = Vector2.Distance(a, b);
            //    float height = BezierCurvePoints[i].y;
            //    bezierPoints2D.Add(new Vector2(bezierPoints2D[i - 1].x + distance2D, height));

            //    minMaxHeight.x = Mathf.Min(minMaxHeight.x, height);
            //    minMaxHeight.y = Mathf.Max(minMaxHeight.y, height);
            //}

            ///// Prepare curve patches
            //List<BezierPatch> bezierPatchList = new List<BezierPatch>(PatchCount);
            //for (int i = 0; i < PatchCount; i++)
            //{
            //    bezierPatchList[i] = new BezierPatch(
            //        bezierPoints2D[(i * 3)],
            //        bezierPoints2D[(i * 3) + 1],
            //        bezierPoints2D[(i * 3) + 2],
            //        bezierPoints2D[(i * 3) + 3]);
            //}

            /// Send curve patches
            //m_Bezier2DBuffer.SetData(bezierPoints2D);

            //Debug.Assert(bezierPoints2D.Count == BezierCurvePoints.Count);
            //Debug.Log("Bezier data set (" + bezierPoints2D.Count + ")");

            return m_Bezier2DBuffer;
        }
    }

    private ComputeBuffer m_Points2DBuffer;
    private ComputeBuffer m_Bezier2DBuffer;

    private Dictionary<Vector3, GameObject> pointsObjects;
    private Material pointMaterial;
    private Material polyLineMaterial;
    private Material boundsMaterial;
    private GameObject pointsParent;
    private GameObject pointPrefab;
    private Bounds boundingBox;

    [System.NonSerialized]
    private WorldSpacePositionSampler posSampler;

    private new string guiText = "";

    private bool modifier;
    private bool addToEnd;
    private bool addToMiddle;
    private bool removeLast;
    private bool removeClosest;

    private bool isInitialized = false;

    public UnityEngine.Events.UnityAction OnPointsListChanged { get; set; }
    public UnityEngine.Events.UnityAction OnBezierPointsChanged { get; set; }

    void Start()
    {
        CreateLineMaterial(out polyLineMaterial, polyLineColor);
        CreateLineMaterial(out boundsMaterial, boundsColor);
        CreatePointMaterial(out pointMaterial, pointColor);

        boundingBox = new Bounds(Vector3.zero, Vector3.zero);
        PointsList = new List<Vector3>();
        BezierCurvePoints = new List<Vector3>();
        pointsObjects = new Dictionary<Vector3, GameObject>();
        pointsParent = new GameObject("Points");
        posSampler = FindObjectOfType<WorldSpacePositionSampler>();

        pointPrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pointPrefab.transform.localScale = new Vector3(pointSize, pointSize, pointSize);
        pointPrefab.transform.parent = pointsParent.transform;
        pointPrefab.GetComponent<MeshRenderer>().material = pointMaterial;
        pointPrefab.SetActive(false);

        GetComponent<NURBS>().ControlPoints = BezierCurvePoints;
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

    private void OnGUI()
    {
        UpdateGUIText();
        GUI.Box(new Rect(10, 10, 250, 30), guiText);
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

        GL.PopMatrix();
    }

    private void UpdateKeyboardInput()
    {
        modifier = Input.GetKey(modifierKey);
        addToEnd = Input.GetKey(addPointToEndKey);
        addToMiddle = addToEnd && modifier;
        removeLast = !addToEnd && Input.GetKey(removeLastPointKey);
        removeClosest = removeLast && modifier;
    }

    private void UpdateGUIText()
    {
        bool any = addToEnd || addToMiddle || removeLast || removeClosest;

        if (any)
        {
            guiText = "Click to ";
            guiText += addToMiddle ? "INSERT a point" : addToEnd ? "APPEND a point" : "";
            guiText += removeClosest ? "REMOVE the CLOSEST point" : removeLast ? "REMOVE the LAST point" : "";
        }
        else
        {
            guiText = "";
        }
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

    private void UpdateBezierCurvePoints()
    {
        if (PointsList == null || PointsList.Count < 2)
        {
            Debug.LogWarning("Points list too small (" + PointsList?.Count + ")");
            BezierCurvePoints.Clear();
            m_Bezier2DBuffer?.Release();
            m_Bezier2DBuffer = null;
            OnBezierPointsChanged?.Invoke();
            return;
        }

        int pointsCount = (PointsList.Count - 1) * 3 + 1; /// Anchors and handles (all control points)
        BezierCurvePoints.Clear();
        BezierCurvePoints.Capacity = pointsCount;

        for (int i = 0; i < PointsList.Count; i++)
        {
            GetPrevAndNext(i, out Vector3 prevDir, out float prevDistance, out Vector3 nextDir, out float nextDistance);

            Vector3 handlesDir = (prevDir * prevDistance + nextDir * nextDistance).normalized;
            Vector3 prevHandle = PointsList[i] - handlesDir * prevDistance * verticalSmoothness * 0.5f;
            Vector3 nextHandle = PointsList[i] + handlesDir * nextDistance * verticalSmoothness * 0.5f;

            if (i > 0) BezierCurvePoints.Add(prevHandle);

            BezierCurvePoints.Add(PointsList[i]);

            if (i < (PointsList.Count - 1)) BezierCurvePoints.Add(nextHandle);
        }

        Debug.Log("Bezier curve updated (" + BezierCurvePoints.Count + ")");

        OnBezierPointsChanged?.Invoke();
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

    private void ClearAll()
    {
        foreach (GameObject g in pointsObjects.Values)
        {
            Destroy(g);
        }
        pointsObjects.Clear();
        PointsList.Clear();
        BezierCurvePoints.Clear();
        m_Points2DBuffer?.Release();
        m_Points2DBuffer = null;
        m_Bezier2DBuffer?.Release();
        m_Bezier2DBuffer = null;

        OnPointsListChanged?.Invoke();
    }

    private void DrawPolygon(List<Vector3> polygon, bool closeLoop = true)
    {
        polyLineMaterial.SetPass(0);
        GL.Begin(GL.LINES);
        int count = polygon.Count;
        for (int i = 0; i < (closeLoop ? count : (count - 1)); i++)
        {
            GL.Vertex(polygon[i]);
            GL.Vertex(polygon[(i + 1) % count]);
        }
        GL.End();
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

    private void OnValidate()
    {
        if (Application.isPlaying && isInitialized)
        {
            pointMaterial.color = pointColor;
            polyLineMaterial.color = polyLineColor;
            boundsMaterial.color = boundsColor;
            polyLineMaterial.SetInt("_ZTest",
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
        m_Points2DBuffer?.Release();
        m_Bezier2DBuffer?.Release();
    }

    //private float Determinant(Vector3 a, Vector3 b, Vector3 c)
    //{
    //    return
    //        a.x * b.y * c.z + a.y * b.z * c.x + a.z * b.x * c.y
    //      - a.z * b.y * c.x - a.y * b.x * c.z - a.z * b.y * c.x;
    //}
}

//#if UNITY_EDITOR
//[CustomEditor(typeof(RoadCreator))]
//public class RoadCreatorEditor : Editor
//{
//    public override void OnInspectorGUI()
//    {
//        base.OnInspectorGUI();

//        if (!Application.isPlaying)
//            return;

//        if(GUILayout.Button("Toggle Line Depth Test"))
//        {

//        }
//    }
//}
//#endif
