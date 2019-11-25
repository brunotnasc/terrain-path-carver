using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

//[RequireComponent(typeof(Camera), typeof(WorldSpacePositionSampler))]
public class BezierPath2D : MonoBehaviour
{
    public GameObject prefab;
    public RectTransform canvas;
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

    public int nColors = 3;

    public bool renderPolylines;
    public bool renderBezierCurves;
    [Range(0, 3)]
    public float bezierSmoothness;


    [Space]
    [Range(0, 2)]
    public float curveWidth;
    [Range(0, 4)]
    public float curveSmoothDist;
    [Range(0.01f, 2f)]
    public float curvePolyBlendFactor;
    [Range(0, 256)]
    public float curveExpBlendFactor;

    [Space]
    [Range(0, 2)]
    public float cutoff = 1;
    [Space]
    [Range(1, 200)]
    public int iterations = 20;

    [Space]
    public bool useBlending = true;

    private List<Polyline2D> polylines = new List<Polyline2D>();
    public List<CubicBezierSpline2D> splines = new List<CubicBezierSpline2D>();
    //private List<Vector2> vertices = new List<Vector2>();

    private bool createPolylineEvent;

    private RenderTexture distanceFieldTexture;
    private ComputeBuffer splineBuffer;
    private ComputeBuffer ctrlPtsBuffer;
    private ComputeShader distanceShader;
    private int distanceKernel;

    private void Start()
    {
        img.color = Color.white;
        //distanceShader = Resources.Load<ComputeShader>("CurveDistanceCompute");
        //distanceKernel = distanceShader.FindKernel("PaintCurveDistance");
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
                splines.Add(new CubicBezierSpline2D(p, bezierSmoothness));
            }
            //showBoundingBox = !showBoundingBox;
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            //smoothness = Mathf.Clamp01(smoothness);

            foreach (CubicBezierSpline2D c in splines)
            {
                c.UpdateHandles(bezierSmoothness);
                c.UpdateMesh();
            }

            UpdateDistanceField();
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
            current = new Polyline2D(prefab, Color.HSVToRGB((float)(polylines.Count % (nColors + 1)) / nColors, 1f, 1f));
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

        //Debug.Log(x + " | " + y);

        current.Add(x, y);
    }

    public void ClearAll()
    {
        foreach (Polyline2D p in polylines)
        {
            p.Clear();
        }

        foreach (CubicBezierSpline2D c in splines)
        {
            c.Clear();
        }

        polylines.Clear();
        splines.Clear();
    }

    private struct Spline
    {
        public Vector2 pivot;
        public Vector4 col;
    }

    public void UpdateDistanceField()
    {
        if (splines == null || splines.Count == 0) return;

        List<Vector2> ctrlPts = new List<Vector2>();
        List<Spline> splineData = new List<Spline>();

        foreach (CubicBezierSpline2D c in this.splines)
        {
            if (c.vertexList.Count == 0) continue;

            splineData.Add(new Spline { col = c.LineColor, pivot = new Vector2(ctrlPts.Count, (c.vertexList.Count - 1) * 3 + 1) });

            for (int i = 0; i < (c.vertexList.Count - 1); i++)
            {
                ctrlPts.Add(c.vertexList[i]);
                ctrlPts.Add(c.handleList[i * 2]);
                ctrlPts.Add(c.handleList[i * 2 + 1]);
            }

            ctrlPts.Add(c.vertexList.Last());
        }

        distanceShader = Resources.Load<ComputeShader>("CurveDistanceCompute");
        distanceKernel = useBlending ? 0 : 1;// distanceShader.FindKernel("PaintCurveDistance");

        if (splineBuffer == null || splineBuffer.count != this.splines.Count)
        {
            splineBuffer?.Release();
            splineBuffer = new ComputeBuffer(this.splines.Count, 6 * sizeof(float));
            Debug.Log("SplineBuffer updated.");
        }

        if (ctrlPtsBuffer == null || ctrlPtsBuffer.count != ctrlPts.Count)
        {
            ctrlPtsBuffer?.Release();
            ctrlPtsBuffer = new ComputeBuffer(ctrlPts.Count, 2 * sizeof(float));
            Debug.Log("CtrlPtsBuffer updated.");
        }

        if (distanceFieldTexture == null || Screen.width != distanceFieldTexture.width || Screen.height != distanceFieldTexture.height)
        {
            distanceFieldTexture?.Release();
            distanceFieldTexture = new RenderTexture(Screen.width, Screen.height, 1, RenderTextureFormat.ARGBFloat, 0);
            distanceFieldTexture.wrapMode = TextureWrapMode.Clamp;
            distanceFieldTexture.enableRandomWrite = true;
            distanceFieldTexture.filterMode = FilterMode.Point;
            distanceFieldTexture.Create();
            img.texture = distanceFieldTexture;

            Debug.Log(string.Format("RenderTexture updated. || Width: {0} Height: {1}", distanceFieldTexture.width, distanceFieldTexture.height));
        }

        splineBuffer.SetData(splineData);
        ctrlPtsBuffer.SetData(ctrlPts);

        distanceShader.SetBuffer(distanceKernel, "_SplineBuffer", splineBuffer);
        distanceShader.SetBuffer(distanceKernel, "_CtrlPtsBuffer", ctrlPtsBuffer);
        distanceShader.SetTexture(distanceKernel, "_DistanceTexture", distanceFieldTexture);
        distanceShader.SetVector("_Resolution", new Vector2(Screen.width, Screen.height));
        distanceShader.SetVector("_CanvasSize", new Vector2(Camera.main.orthographicSize * 2f * Camera.main.aspect, Camera.main.orthographicSize * 2f));
        distanceShader.SetInt("_SplineCount", splines.Count);
        distanceShader.SetFloat("_Width", curveWidth);
        distanceShader.SetFloat("_Smoothing", curveSmoothDist);
        distanceShader.SetFloat("_PolyBlendFactor", curvePolyBlendFactor);
        distanceShader.SetFloat("_ExpBlendFactor", curveExpBlendFactor);
        distanceShader.SetFloat("_Cutoff", cutoff);
        distanceShader.SetInt("_Iterations", iterations);

        int gx = Mathf.CeilToInt((float)Screen.width / 8);
        int gy = Mathf.CeilToInt((float)Screen.height / 8);

        distanceShader.Dispatch(distanceKernel, gx, gy, 1);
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
            foreach (CubicBezierSpline2D c in splines)
            {
                c.Render();
            }
        }
    }

    private void OnApplicationQuit()
    {
        splineBuffer?.Release();
        ctrlPtsBuffer?.Release();
    }

    private void OnApplicationFocus(bool focus)
    {
        if (focus) UpdateDistanceField();
    }

    private void OnGUI()
    {
        if(GUILayout.Button("UpdateBezierMesh"))
        {
            foreach(CubicBezierSpline2D b in splines)
            {
                b.UpdateMesh();
            }
            UpdateDistanceField();
        }
    }
}
