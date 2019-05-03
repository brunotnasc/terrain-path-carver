using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public class RoadCreator : MonoBehaviour
{
    [Header("Points")]
    public Color pointColor = Color.gray;
    //public Color hullPointColor = Color.red;
    [Range(0.05f, 20f)] public float pointSize = 1f;

    [Header("Lines")]
    public bool showPolygonLine = true;
    public bool closeLoop = true;
    //public bool showConvexHullLine = true;
    public bool showBoundingBox = true;
    public Color polyLineColor = Color.blue;
    //public Color hullLineColor = Color.cyan;
    public Color boundsColor = Color.white;

    [Header("Keys")]
    public KeyCode addPointKey = KeyCode.LeftControl;
    public KeyCode removeLastPointKey = KeyCode.LeftShift;
    public KeyCode removeClosestKeyMod = KeyCode.LeftControl; // hold this with the removeLastPointKey
    //public KeyCode pointLocationKey = KeyCode.LeftAlt; // hold this with the removeLastPointKey
    [Space]
    public KeyCode clearAllKey = KeyCode.Escape;
    //public KeyCode clearHullKey = KeyCode.Backspace;
    [Space]
    //public KeyCode findConvexHullKey = KeyCode.Space;
    public KeyCode polyLineToggleKey = KeyCode.P;
    //public KeyCode hullLineToggleKey = KeyCode.H;
    public KeyCode boundsToggleKey = KeyCode.B;

    [Space]
    //public PointLocation.PointLocation2DMode locationMode = PointLocation.PointLocation2DMode.Raycast;

    private List<Vector3> pointsList;
    //private List<Vector3> hullPointsList;
    private Dictionary<Vector3, GameObject> pointsObjects;
    private Material pointMaterial;
    //private Material hullPointMaterial;
    private Material polyLineMaterial;
    //private Material hullLineMaterial;
    private Material boundsMaterial;
    //private Camera cam;
    private GameObject pointsParent;
    private GameObject pointPrefab;
    private Bounds boundingBox;

    //private GameObject tmpPoint;
    //private bool tmpLocation;

    [System.NonSerialized]
    private WorldSpacePositionSampler posSampler;

    private bool isInitialized = false;

    void Start()
    {
        pointsList = new List<Vector3>();
        //hullPointsList = new List<Vector3>();
        pointsObjects = new Dictionary<Vector3, GameObject>();

        CreateLineMaterial(out polyLineMaterial, polyLineColor);
        //CreateLineMaterial(out hullLineMaterial, hullLineColor);
        CreateLineMaterial(out boundsMaterial, boundsColor);

        CreatePointMaterial(out pointMaterial, pointColor);
        //CreatePointMaterial(out hullPointMaterial, hullPointColor);

        pointsParent = new GameObject("Points");

        pointPrefab = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pointPrefab.transform.localScale = new Vector3(pointSize, pointSize, pointSize);
        pointPrefab.transform.parent = pointsParent.transform;
        pointPrefab.GetComponent<MeshRenderer>().material = pointMaterial;
        pointPrefab.SetActive(false);

        //cam = GetComponent<Camera>();
        boundingBox = new Bounds(Vector3.zero, Vector3.zero);

        posSampler = FindObjectOfType<WorldSpacePositionSampler>();

        isInitialized = true;
    }

    void CreateLineMaterial(out Material mat, Color color)
    {
        mat = new Material(Shader.Find("Hidden/Internal-Colored"));
        mat.color = color;
        mat.hideFlags = HideFlags.HideAndDontSave;
        mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
        mat.SetInt("_ZWrite", 0);
    }

    void CreatePointMaterial(out Material mat, Color color)
    {
        mat = new Material(Shader.Find("Standard"));
        mat.color = color;
    }

    void UpdateBounds()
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

    void Update()
    {
        /// Add/Remove points
        if (Input.GetKeyUp(KeyCode.Mouse0))
        {
            //if (Input.GetKey(pointLocationKey))
            //{
            //    LocatePoint();
            //}
            //else 
            if (Input.GetKey(removeLastPointKey))
            {
                if (Input.GetKey(removeClosestKeyMod))
                {
                    RemovePoint(true);
                }
                else
                {
                    RemovePoint(false);
                }
            }
            else if (Input.GetKey(addPointKey))
            {
                AddPoint();
            }
        }

        //if (Input.GetKeyUp(pointLocationKey))
        //{
        //    RemoveTempPoint();
        //}

        ///// Convex Hull 2D
        //if (Input.GetKeyUp(findConvexHullKey))
        //{
        //    ShowHull();
        //}

        ///// Clear
        //if (Input.GetKeyUp(clearHullKey))
        //{
        //    ClearHull();
        //}
        if (Input.GetKeyUp(clearAllKey))
        {
            ClearAll();
        }


        /// Toggles
        if (Input.GetKeyUp(polyLineToggleKey))
        {
            showPolygonLine = !showPolygonLine;
        }
        //if (Input.GetKeyUp(hullLineToggleKey))
        //{
        //    showConvexHullLine = !showConvexHullLine;
        //}
        if (Input.GetKeyUp(boundsToggleKey))
        {
            showBoundingBox = !showBoundingBox;
        }
    }

    void AddPoint()
    {
        //Vector2 mousePos = Input.mousePosition;
        //Vector3 point = cam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, cam.nearClipPlane));
        Vector3 point = posSampler.SampleCursorPosition();
        //point.z = 0;

        if (pointsObjects.ContainsKey(point))
        {
            return; // already exists
        }

        pointsList.Add(point);

        GameObject pointObject = Instantiate(pointPrefab, point, Quaternion.identity, pointsParent.transform);
        pointObject.SetActive(true);
        pointsObjects.Add(point, pointObject);
    }

    void RemovePoint(bool removeClosest = false)
    {
        if (pointsList.Count == 0)
        {
            return;
        }

        int pointIndex;

        if (removeClosest)
        {
            //Vector2 mousePos = Input.mousePosition;
            //Vector2 point = cam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, cam.nearClipPlane));
            Vector3 point = posSampler.SampleCursorPosition();

            pointIndex = 0;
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
        }
        else
        {
            pointIndex = pointsList.Count - 1; // last
        }

        Vector2 p = pointsList[pointIndex];
        Destroy(pointsObjects[p].gameObject);
        pointsObjects.Remove(p);
        pointsList.RemoveAt(pointIndex);
    }

    //void RemoveTempPoint()
    //{
    //    if (tmpPoint != null)
    //    {
    //        Destroy(tmpPoint);
    //    }
    //    tmpPoint = null;
    //    tmpLocation = false;
    //}

    //void LocatePoint()
    //{
    //    RemoveTempPoint();

    //    Vector2 mousePos = Input.mousePosition;
    //    Vector3 point = cam.ScreenToWorldPoint(new Vector3(mousePos.x, mousePos.y, cam.nearClipPlane));
    //    point.z = 0;

    //    tmpPoint = Instantiate(pointPrefab, point, Quaternion.identity, transform);
    //    tmpPoint.SetActive(true);

    //    List<Vector2> vec2List = pointsList.Select(p => new Vector2(p.x, p.y)).ToList();
    //    tmpLocation = PointLocation.IsPointInPolygon(point, vec2List, locationMode);
    //}

    //void ShowHull()
    //{
    //    List<Vector2> vec2List = pointsList.Select(p => new Vector2(p.x, p.y)).ToList();
    //    hullPointsList = ConvexHull2D.JarvisMarch(vec2List).Select(p => new Vector3(p.x, p.y, 0f)).ToList();

    //    if (hullPointsList == null || hullPointsList.Count < 3)
    //    {
    //        return;
    //    }

    //    foreach (Vector3 point in pointsList)
    //    {
    //        if (hullPointsList.Contains(point))
    //        {
    //            pointsObjects[point].GetComponent<MeshRenderer>().material = hullPointMaterial;
    //        }
    //        else
    //        {
    //            pointsObjects[point].GetComponent<MeshRenderer>().material = pointMaterial;
    //        }
    //    }

    //    showPolygonLine = false;
    //    showConvexHullLine = true;
    //}

    //void ClearHull()
    //{
    //    foreach (GameObject g in pointsObjects.Values)
    //    {
    //        g.GetComponent<MeshRenderer>().material = pointMaterial;
    //    }
    //    hullPointsList.Clear();
    //}

    void ClearAll()
    {
        //ClearHull();
        foreach (GameObject g in pointsObjects.Values)
        {
            Destroy(g);
        }
        pointsObjects.Clear();
        pointsList.Clear();
    }

    private void OnGUI()
    {
        string text = "";

        //if (Input.GetKey(pointLocationKey))
        //{
        //    if (tmpPoint != null)
        //    {
        //        text = "Is point in polygon: " + tmpLocation.ToString().ToUpper();
        //    }
        //    else
        //    {
        //        text = "Click to LOCATE point";
        //    }
        //}
        //else 
        if (Input.GetKey(removeLastPointKey))
        {
            text = "Click to REMOVE the LAST point";

            if (Input.GetKey(removeClosestKeyMod))
            {
                text = "Click to REMOVE the CLOSEST point";
            }
        }
        else if (Input.GetKey(addPointKey))
        {
            text = "Click to ADD a point";
        }

        GUI.Box(new Rect(10, 10, 250, 30), text);
    }

    private void OnRenderObject()
    {
        if (pointsList.Count == 0)
        {
            return;
        }

        UpdateBounds();

        GL.PushMatrix();
        GL.MultMatrix(pointsParent.transform.localToWorldMatrix);// * Matrix4x4.Translate(Vector3.forward * (cam.nearClipPlane + Mathf.Epsilon)));

        if (showBoundingBox)
        {
            DrawBounds(boundingBox);

            //Vector3 tl = new Vector3(boundingBox.min.x, boundingBox.max.y, boundingBox.min.z);
            //Vector3 br = new Vector3(boundingBox.max.x, boundingBox.min.y, boundingBox.min.z);

            //boundsMaterial.SetPass(0);
            //GL.Begin(GL.LINES);
            //GL.Vertex(boundingBox.min);
            //GL.Vertex(tl);
            //GL.Vertex(tl);
            //GL.Vertex(boundingBox.max);
            //GL.Vertex(boundingBox.max);
            //GL.Vertex(br);
            //GL.Vertex(br);
            //GL.Vertex(boundingBox.min);
            //GL.End();
        }

        if (showPolygonLine)
        {
            polyLineMaterial.SetPass(0);
            GL.Begin(GL.LINES);
            int count = pointsList.Count;
            for (int i = 0; i < (closeLoop ? count : (count - 1)); i++)
            {
                //Debug.Assert(pointsList[i].z == 0);
                GL.Vertex(pointsList[i]);
                GL.Vertex(pointsList[(i + 1) % count]);
            }
            GL.End();
        }

        //if (showConvexHullLine && hullPointsList.Count > 2)
        //{
        //    hullLineMaterial.SetPass(0);
        //    GL.Begin(GL.LINES);
        //    int count = hullPointsList.Count;
        //    for (int i = 0; i < count; i++)
        //    {
        //        GL.Vertex(hullPointsList[i]);
        //        GL.Vertex(hullPointsList[(i + 1) % count]);
        //    }
        //    GL.End();
        //}

        GL.PopMatrix();
    }

    private void DrawBounds(Bounds bounds)
    {
        Vector3 utl = new Vector3(boundingBox.min.x, boundingBox.max.y, boundingBox.max.z);
        Vector3 utr = new Vector3(boundingBox.max.x, boundingBox.max.y, boundingBox.max.z);
        Vector3 ubl = new Vector3(boundingBox.min.x, boundingBox.max.y, boundingBox.min.z);
        Vector3 ubr = new Vector3(boundingBox.max.x, boundingBox.max.y, boundingBox.min.z);

        Vector3 ltl = new Vector3(boundingBox.min.x, boundingBox.min.y, boundingBox.max.z);
        Vector3 ltr = new Vector3(boundingBox.max.x, boundingBox.min.y, boundingBox.max.z);
        Vector3 lbl = new Vector3(boundingBox.min.x, boundingBox.min.y, boundingBox.min.z);
        Vector3 lbr = new Vector3(boundingBox.max.x, boundingBox.min.y, boundingBox.min.z);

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
            //hullPointMaterial.color = hullPointColor;
            polyLineMaterial.color = polyLineColor;
            //hullLineMaterial.color = hullLineColor;
            boundsMaterial.color = boundsColor;

            pointPrefab.transform.localScale = new Vector3(pointSize, pointSize, pointSize);

            foreach (GameObject g in pointsObjects.Values)
            {
                g.transform.localScale = new Vector3(pointSize, pointSize, pointSize);
            }
        }
    }
}
