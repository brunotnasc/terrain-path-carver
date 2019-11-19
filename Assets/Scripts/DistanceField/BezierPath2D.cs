using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

//[RequireComponent(typeof(Camera), typeof(WorldSpacePositionSampler))]
public class BezierPath2D : MonoBehaviour
{
    public GameObject prefab;

    public UnityEngine.UI.RawImage img;

    [Header("Keys")]
    public KeyCode addPointToEndKey = KeyCode.LeftControl;
    public KeyCode removeLastPointKey = KeyCode.LeftAlt;
    public KeyCode modifierKey = KeyCode.LeftShift; /// addToMiddle / removeClosest
    [Space]
    public KeyCode clearAllKey = KeyCode.Escape;
    [Space]
    public KeyCode polyLineToggleKey = KeyCode.P;
    public KeyCode boundsToggleKey = KeyCode.B;

    private bool modifier;
    private bool addToEnd;
    private bool addToMiddle;
    private bool removeLast;
    private bool removeClosest;

    public bool renderPolylines;
    public bool renderBezierCurves;
    [Range(0, 1)]
    public float smoothness;

    private List<Polyline2D> polylines = new List<Polyline2D>();
    private List<Bezier2D> splines = new List<Bezier2D>();
    //private List<Vector2> vertices = new List<Vector2>();

    private bool createPolylineEvent;

    private RenderTexture distanceFieldTexture;
    private ComputeBuffer splineBuffer;
    private ComputeBuffer ctrlPtsBuffer;
    private ComputeShader distanceShader;
    private int distanceKernel;

    private void Start()
    {
        distanceShader = Resources.Load<ComputeShader>("CurveDistanceCompute");
        distanceKernel = distanceShader.FindKernel("PaintCurveDistance");
    }

    void Update()
    {
        //UpdateKeyboardInput();

        /// Add/Remove points
        if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyUp(KeyCode.Mouse0))
        {
            AddVertex();
            //if (addToMiddle)
            //{
            //    InsertPointInTheClosestSegment();
            //}
            //else if (addToEnd)
            //{
            //    AppendPointToTheEnd();
            //}
            //else if (removeClosest)
            //{
            //    RemoveClosestPoint();
            //}
            //else if (removeLast)
            //{
            //    RemoveLastPoint();
            //}
        }

        if (createPolylineEvent && Input.GetKeyUp(KeyCode.LeftControl))
        {
            createPolylineEvent = false;
            polylines.Last().UpdateMesh();
        }

        if (Input.GetKeyUp(clearAllKey))
        {
            ClearAll();
        }

        /// Toggles
        if (Input.GetKeyUp(polyLineToggleKey))
        {
            UpdateDistanceField();
            //showPolygonLine = !showPolygonLine;
        }

        if (Input.GetKeyUp(boundsToggleKey))
        {
            foreach (Polyline2D p in polylines)
            {
                splines.Add(new Bezier2D(p, smoothness));
            }
            //showBoundingBox = !showBoundingBox;
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            //smoothness = Mathf.Clamp01(smoothness);

            foreach (Bezier2D c in splines)
            {
                c.UpdateHandles(smoothness);
                c.UpdateMesh();
            }
        }
    }

    //private void UpdateKeyboardInput()
    //{
    //    modifier = Input.GetKey(modifierKey);
    //    addToEnd = Input.GetKey(addPointToEndKey);
    //    addToMiddle = addToEnd && modifier;
    //    removeLast = !addToEnd && Input.GetKey(removeLastPointKey);
    //    removeClosest = removeLast && modifier;
    //}

    private void AddVertex()
    {
        Polyline2D current;

        if (!createPolylineEvent)
        {
            createPolylineEvent = true;
            current = new Polyline2D(prefab, Color.HSVToRGB((float)(polylines.Count % 6) / 5f, 1f, 1f));
            polylines.Add(current);
        }
        else
        {
            current = polylines.Last();
        }

        Vector2 mPos = Input.mousePosition;
        int w = Screen.width;
        int h = Screen.height;

        if (mPos.x < 0 || mPos.x > w || mPos.y < 0 || mPos.y > h)
        {
            //Debug.Log("Out of screen bounds.");
            return;
        }

        float projSize = 2f * Camera.main.orthographicSize;
        Vector2 canvasSize = new Vector2(projSize * ((float)w / h), projSize);
        float x = (mPos.x / w) * canvasSize.x - canvasSize.x * 0.5f;
        float y = (mPos.y / h) * canvasSize.y - canvasSize.y * 0.5f;

        //Debug.Log(string.Format("MousePos: {0}, {1} || Screen: {2}, {3} || H-y: {4} || Final: {5}, {6}", mPos.x, mPos.y,
        //    w, h, (h - mPos.y), x, y));

        current.Add(x, y);
    }

    public void ClearAll()
    {
        foreach (Polyline2D p in polylines)
        {
            p.Clear();
        }

        foreach (Bezier2D c in splines)
        {
            c.Clear();
        }

        polylines.Clear();
        splines.Clear();
    }

    private struct Spline
    {
        public Color col;
        public Vector2 pivot;
    }

    public void UpdateDistanceField()
    {
        List<Vector2> ctrlPts = new List<Vector2>();
        List<Spline> splineData = new List<Spline>();

        foreach (Bezier2D c in this.splines)
        {
            splineData.Add(new Spline { col = c.Color, pivot = new Vector2(ctrlPts.Count, (c.anchors.Count - 1) * 3 + 1) });

            for (int i = 0; i < (c.anchors.Count - 1); i++)
            {
                ctrlPts.Add(c.anchors[i]);
                ctrlPts.Add(c.handles[i * 2]);
                ctrlPts.Add(c.handles[i * 2 + 1]);
            }

            ctrlPts.Add(c.anchors.Last());
        }

        if (splineBuffer == null || splineBuffer.count != this.splines.Count)
        {
            splineBuffer?.Release();
            splineBuffer = new ComputeBuffer(this.splines.Count, 6 * sizeof(float));
            distanceShader.SetBuffer(distanceKernel, "_SplineBuffer", splineBuffer);
        }

        if (ctrlPtsBuffer == null || ctrlPtsBuffer.count != ctrlPts.Count)
        {
            ctrlPtsBuffer?.Release();
            ctrlPtsBuffer = new ComputeBuffer(ctrlPts.Count, 2 * sizeof(float));
            distanceShader.SetBuffer(distanceKernel, "_CtrlPtsBuffer", ctrlPtsBuffer);
        }

        if (distanceFieldTexture == null || Screen.width != distanceFieldTexture.width || Screen.height != distanceFieldTexture.height)
        {
            distanceFieldTexture?.Release();
            distanceFieldTexture = new RenderTexture(Screen.width, Screen.height, 1, RenderTextureFormat.ARGBFloat, 0);
            distanceFieldTexture.wrapMode = TextureWrapMode.Clamp;
            distanceFieldTexture.enableRandomWrite = true;
            distanceFieldTexture.filterMode = FilterMode.Point;
            distanceFieldTexture.Create();
            distanceShader.SetTexture(distanceKernel, "_DistanceTexture", distanceFieldTexture);
            distanceShader.SetVector("_Resolution", new Vector2(Screen.width, Screen.height));
            img.texture = distanceFieldTexture;

            distanceShader.SetInt("_SplineCount", splines.Count);
        }

        splineBuffer.SetData(splineData);
        ctrlPtsBuffer.SetData(ctrlPts);

        int gx = Mathf.CeilToInt((float)Screen.width / 8);
        int gy = Mathf.CeilToInt((float)Screen.height / 8);

        distanceShader.Dispatch(distanceKernel, gx, gy, splines.Count);

    }

    private void OnRenderObject()
    {
        if (renderPolylines)
        {
            foreach (Polyline2D p in polylines)
            {
                p.Render();
            }
        }

        if (renderBezierCurves)
        {
            foreach (Bezier2D c in splines)
            {
                c.Render();
            }
        }
    }
}
