using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

//[RequireComponent(typeof(Camera), typeof(WorldSpacePositionSampler))]
public class PathManager : MonoBehaviour
{
    public RectTransform canvas;
    public UnityEngine.UI.RawImage img;

    [Header("Keys")]
    public KeyCode addPointToEndKey = KeyCode.LeftControl;
    public KeyCode removeLastPointKey = KeyCode.LeftAlt;
    [Space]
    public KeyCode clearAllKey = KeyCode.Escape;
    [Space]
    public KeyCode quadraticModifierKey = KeyCode.LeftShift;
    [Space]
    public KeyCode updateDistanceField = KeyCode.P;

    //private bool modifier;
    //private bool addToEnd;
    //private bool addToMiddle;
    //private bool removeLast;
    //private bool removeClosest;

    public int nColors = 3;

    [Header("Spline Parameters")]
    public bool renderSplines;
    public bool renderCurves;
    public bool renderLineSegments;
    public bool renderContolPolygon;
    public bool renderAnchors;
    public bool renderHandles;
    [Range(-5f, 5f)]
    public float splineSmoothness;
    [Space]
    [Range(0.01f, 2f)]
    public float radius = 0.5f;
    [Range(3, 20)]
    public int resolution = 3;

    [Header("Distance Field Parameters")]
    [Range(0, 2)]
    public float dfWidth;
    [Range(0, 4)]
    public float dfSmoothingDistance;
    [Range(0.01f, 2f)]
    public float curvePolyBlendFactor;
    [Range(0, 256)]
    public float curveExpBlendFactor;
    [Space]
    [Range(0, 2)]
    public float cutoffValue = 1;
    [Space]
    [Range(1, 200)]
    public int iterations = 20;
    [Space]
    public bool useBlending = true;

    [Space]
    public List<GenericBezierSpline2D> splines = new List<GenericBezierSpline2D>();

    private GenericBezierSpline2D currentSpline;
    private RenderTexture distanceFieldTexture;
    private ComputeBuffer splineBuffer;
    private ComputeBuffer ctrlPtsBuffer;
    private ComputeShader distanceShader;
    private int distanceKernel;

    private void Start()
    {
        //distanceShader = Resources.Load<ComputeShader>("CurveDistanceCompute");
        //distanceKernel = distanceShader.FindKernel("PaintCurveDistance");
    }

    void Update()
    {
        //UpdateKeyboardInput();

        /// Add/Remove points
        if (Input.GetKey(addPointToEndKey) && Input.GetKeyUp(KeyCode.Mouse0))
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
        if (Input.GetKeyUp(addPointToEndKey))
        {
            currentSpline = null;
        }

        if (Input.GetKeyUp(clearAllKey))
        {
            ClearAll();
        }

        if (Input.GetKeyUp(updateDistanceField))
        {
            UpdateDistanceField();
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            foreach (GenericBezierSpline2D c in splines)
            {
                c.UpdateHandles(splineSmoothness);
                c.UpdateMeshes(radius, resolution);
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
        if (currentSpline == null)
        {
            if (Input.GetKey(quadraticModifierKey))
            {
                currentSpline = new QuadraticBezierSpline2D(
                    Color.HSVToRGB((float)(splines.Count % (nColors + 1)) / nColors, 1f, 1f),
                    Color.HSVToRGB((float)(splines.Count % (nColors + 1)) / nColors, 0.75f, 1f),
                    splineSmoothness);
            }
            else
            {
                currentSpline = new CubicBezierSpline2D(
                    Color.HSVToRGB((float)(splines.Count % (nColors + 1)) / nColors, 1f, 1f),
                    Color.HSVToRGB((float)(splines.Count % (nColors + 1)) / nColors, 0.75f, 1f),
                    splineSmoothness);
            }
            splines.Add(currentSpline);
        }

        Vector2 mPos = Input.mousePosition;
        int w = Screen.width;
        int h = Screen.height;

        if (mPos.x < 0 || mPos.x > w || mPos.y < 0 || mPos.y > h) /// Out of screen bounds
            return;

        float projSize = 2f * Camera.main.orthographicSize;
        Vector2 canvasSize = new Vector2(projSize * ((float)w / h), projSize);
        float x = (mPos.x / w) * canvasSize.x - canvasSize.x * 0.5f;
        float y = (mPos.y / h) * canvasSize.y - canvasSize.y * 0.5f;

        currentSpline.AddVertex(new Vector2(x, y));
        currentSpline.UpdateMeshes(radius, resolution);
    }

    public void ClearAll()
    {
        foreach (GenericBezierSpline2D c in splines)
        {
            c.Clear();
        }
        splines.Clear();
    }

    private struct SplineData
    {
        public Vector2 pivot;
        public Vector4 col;
    }

    public void UpdateDistanceField()
    {
        if (splines == null || splines.Count == 0) return;

        List<Vector2> ctrlPts = new List<Vector2>();
        List<SplineData> splineData = new List<SplineData>();

        foreach (GenericBezierSpline2D c in this.splines)
        {
            if (c.vertexList.Count == 0) continue;

            splineData.Add(new SplineData { col = c.LineColor, pivot = new Vector2(ctrlPts.Count, (c.vertexList.Count - 1) * c.Degree + 1) });

            for (int i = 0; i < (c.vertexList.Count - 1); i++)
            {
                ctrlPts.Add(c.vertexList[i]);
                ctrlPts.Add(c.handleList[i * (c.Degree - 1)]);
                if (c.Degree == 3) ctrlPts.Add(c.handleList[i * 2 + 1]);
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
            img.color = Color.white;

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
        distanceShader.SetFloat("_Width", dfWidth);
        distanceShader.SetFloat("_Smoothing", dfSmoothingDistance);
        distanceShader.SetFloat("_PolyBlendFactor", curvePolyBlendFactor);
        distanceShader.SetFloat("_ExpBlendFactor", curveExpBlendFactor);
        distanceShader.SetFloat("_Cutoff", cutoffValue);
        distanceShader.SetInt("_Iterations", iterations);

        int gx = Mathf.CeilToInt((float)Screen.width / 8);
        int gy = Mathf.CeilToInt((float)Screen.height / 8);

        distanceShader.Dispatch(distanceKernel, gx, gy, 1);
    }

    private void OnRenderObject()
    {
        if (renderSplines)
        {
            foreach (GenericBezierSpline2D c in splines)
            {
                c.RenderCurve = renderCurves;
                c.RenderLine = renderLineSegments;
                c.RenderControlPolygon = renderContolPolygon;
                c.RenderVertices = renderAnchors;
                c.RenderHandles = c.RenderHandleLines = renderHandles;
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
        //if (GUILayout.Button("UpdateBezierMesh"))
        //{
        //    foreach (CubicBezierSpline2D b in splines)
        //    {
        //        b.UpdateMeshes(radius, resolution);
        //    }
        //    UpdateDistanceField();
        //}
    }
}
