using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

[RequireComponent(typeof(Camera))]
public class RoadCreator : MonoBehaviour
{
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

    private List<Vector3> pointsList;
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

    void Start()
    {
        CreateLineMaterial(out polyLineMaterial, polyLineColor);
        CreateLineMaterial(out boundsMaterial, boundsColor);
        CreatePointMaterial(out pointMaterial, pointColor);

        boundingBox = new Bounds(Vector3.zero, Vector3.zero);
        pointsList = new List<Vector3>();
        pointsObjects = new Dictionary<Vector3, GameObject>();
        pointsParent = new GameObject("Points");
        posSampler = FindObjectOfType<WorldSpacePositionSampler>();

        pointPrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pointPrefab.transform.localScale = new Vector3(pointSize, pointSize, pointSize);
        pointPrefab.transform.parent = pointsParent.transform;
        pointPrefab.GetComponent<MeshRenderer>().material = pointMaterial;
        pointPrefab.SetActive(false);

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
        if (pointsList.Count == 0)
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
            DrawPolygon(pointsList, closeLoop);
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
        if (pointsList.Count == 0)
        {
            boundingBox.SetMinMax(Vector3.zero, Vector3.zero);
        }

        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;

        foreach (Vector3 point in pointsList)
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
        if (pointsList.Count < 2)
        {
            Debug.LogError("No line segment to append to. The points list must have at least 2 points.");
            return;
        }

        Vector3 point = posSampler.SampleCursorPosition();

        if (pointsList.Count == 2) /// Only one line segment exists
        {
            AddPoint(point, 1);
            return;
        }

        int index = GetClosestPoint(point);
        int prevIndex = index == 0 ? 0 : index == (pointsList.Count - 1) ? index - 2 : index - 1;
        int nextIndex = Mathf.Min(prevIndex + 2, pointsList.Count - 1);

        index = prevIndex + 1;

        Vector3 lineA = pointsList[index] - pointsList[prevIndex];
        Vector3 lineB = pointsList[nextIndex] - pointsList[index];
        Plane dividingPlane = new Plane(lineA + lineB, pointsList[index]);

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
            pointsList.Insert(Mathf.Clamp(index, 0, pointsList.Count - 1), point);
        }
        else
        {
            pointsList.Add(point);
        }

        GameObject pointObject = Instantiate(pointPrefab, point, Quaternion.identity, pointsParent.transform);
        pointObject.SetActive(true);
        pointsObjects.Add(point, pointObject);
    }

    private void RemoveLastPoint()
    {
        RemovePoint(pointsList.Count - 1);
    }

    private void RemoveClosestPoint()
    {
        Vector3 point = posSampler.SampleCursorPosition();
        int index = GetClosestPoint(point);
        RemovePoint(index);
    }

    private void RemovePoint(int index)
    {
        if (pointsList.Count == 0)
        {
            Debug.LogWarning("Can't remove from an empty list.");
            return;
        }

        if (index < 0 || index > (pointsList.Count - 1))
        {
            Debug.LogError("Invalid index (" + index + " / " + (pointsList.Count - 1) + ")");
            return;
        }

        Vector3 p = pointsList[index];
        Destroy(pointsObjects[p].gameObject);
        pointsObjects.Remove(p);
        pointsList.RemoveAt(index);
    }

    private int GetClosestPoint(Vector3 point)
    {
        if (pointsList.Count == 0)
        {
            return -1;
        }

        int pointIndex = 0;
        float closestDistance = Vector3.Distance(pointsList[pointIndex], point);

        for (int i = 1; i < pointsList.Count; i++)
        {
            float currentDistance = Vector3.Distance(pointsList[i], point);

            if (currentDistance < closestDistance)
            {
                closestDistance = currentDistance;
                pointIndex = i;
            }
        }

        return pointIndex;
    }

    private void ClearAll()
    {
        foreach (GameObject g in pointsObjects.Values)
        {
            Destroy(g);
        }
        pointsObjects.Clear();
        pointsList.Clear();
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
        }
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
