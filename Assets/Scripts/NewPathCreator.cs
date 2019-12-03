using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;


public class NewPathCreator : MonoBehaviour
{
    public List<int> ll = new List<int> { 4, 5, 6 };
    public List<List<int>> lll = new List<List<int>> { new List<int> { 1, 2, 3 }, new List<int> { 11, 22, 33 } };

    [Header("Split Curve")]
    public int splitCurveIndex;
    [Range(0, 1)]
    public float splitCurveParameter;
    public bool splitAtInflectionPoint;

    [Header("Keys")]
    public KeyCode pushVertexKey = KeyCode.LeftControl;
    public KeyCode popVertexKey = KeyCode.LeftShift;
    public KeyCode clearAllKey = KeyCode.Escape;
    public KeyCode quadraticModifierKey = KeyCode.Space;
    public KeyCode updateDistanceField = KeyCode.D;

    public int nColors = 3;

    public GeometricContinuity continuity;

    [Header("Spline Parameters")]
    public bool renderSplines;
    public bool renderCurves;
    public bool renderLineSegments;
    public bool renderContolPolygon;
    public bool renderAnchors;
    public bool renderHandles;
    public bool renderMiddlePoints;
    public bool renderInflectionPoints;
    [Range(-5f, 5f)]
    public float splineSmoothness;
    [Space]
    [Range(0.01f, 2f)]
    public float radius = 0.5f;
    [Range(3, 20)]
    public int resolution = 3;

    //[Header("Distance Field Parameters")]
    //[Range(0, 2)]
    //public float dfWidth;
    //[Range(0, 4)]
    //public float dfSmoothingDistance;
    //[Range(0.01f, 2f)]
    //public float curvePolyBlendFactor;
    //[Range(0, 256)]
    //public float curveExpBlendFactor;
    //[Space]
    //[Range(0, 2)]
    //public float cutoffValue = 1;
    //[Space]
    //[Range(1, 200)]
    //public int iterations = 20;
    //[Space]
    //public bool useBlending = true;

    [Space]
    public List<GenericBezierSpline<Vector3D>> splines = new List<GenericBezierSpline<Vector3D>>();

    public string splinesToRender = "all";

    private GenericBezierSpline<Vector3D> currentSpline;
    //private RenderTexture distanceFieldTexture;
    //private ComputeBuffer splineBuffer;
    //private ComputeBuffer ctrlPtsBuffer;
    //private ComputeShader distanceShader;
    //private int distanceKernel;
    private string infoText = string.Empty;

    private WorldSpacePositionSampler positionSampler;

    private void Start()
    {
        positionSampler = Camera.main.GetComponent<WorldSpacePositionSampler>();
        if (positionSampler == null)
        {
            Debug.LogError("Main camera doesn't have a WorldSpacePositionSampler!");
        }
        //distanceShader = Resources.Load<ComputeShader>("CurveDistanceCompute");
        //distanceKernel = distanceShader.FindKernel("PaintCurveDistance");
    }

    void Update()
    {
        //UpdateKeyboardInput();

        /// Add/Remove points
        if (Input.GetKey(pushVertexKey) && Input.GetKeyUp(KeyCode.Mouse0))
        {
            if (Input.GetKey(popVertexKey))
            {
                PopVertex();
            }
            else
            {
                PushVertex();
            }
        }
        if (Input.GetKeyUp(pushVertexKey))
        {
            currentSpline = null;
            infoText = string.Empty;
        }

        if (Input.GetKeyUp(clearAllKey))
        {
            ClearAll();
        }

        if (Input.GetKeyUp(updateDistanceField))
        {
            //UpdateDistanceField();
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            foreach (GenericBezierSpline<Vector3D> s in splines)
            {
                //c.UpdateHandles(splineSmoothness, continuity);
                s.UpdateMeshes(radius, resolution);
            }
            //UpdateDistanceField();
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

    private void PushVertex()
    {
        if (currentSpline == null)
        {
            Color lineColor = Color.HSVToRGB((float)(splines.Count % (nColors + 1)) / nColors, 1f, 1f);
            Color vertexColor = Color.HSVToRGB((float)(splines.Count % (nColors + 1)) / nColors + (0.3f / (nColors + 1)), 1f, 1f);
            if (Input.GetKey(quadraticModifierKey))
            {
                currentSpline = new QuadraticBezierSpline3D(lineColor, vertexColor, splineSmoothness, continuity);
                infoText = "Creating Quadratic Curve";
            }
            else
            {
                currentSpline = new CubicBezierSpline3D(lineColor, vertexColor, splineSmoothness, continuity);
                infoText = "Creating Cubic Curve";
            }
            splines.Add(currentSpline);
        }

        /*
        Vector2 mPos = Input.mousePosition;
        int w = Screen.width;
        int h = Screen.height;

        if (mPos.x < 0 || mPos.x > w || mPos.y < 0 || mPos.y > h) /// Out of screen bounds
            return;

        float projSize = 2f * Camera.main.orthographicSize;
        Vector2 canvasSize = new Vector2(projSize * ((float)w / h), projSize);
        float x = (mPos.x / w) * canvasSize.x - canvasSize.x * 0.5f;
        float y = (mPos.y / h) * canvasSize.y - canvasSize.y * 0.5f;
        currentSpline.PushVertex(new Vector2(x, y));
        */

        Vector3 pos = positionSampler.SampleCursorPosition();
        currentSpline.PushVertex(pos);
        currentSpline.UpdateMeshes(radius, resolution);
    }

    private void PopVertex()
    {
        if (currentSpline == null) return;
        if (currentSpline.vertexList.Count == 0)
        {
            splines.Remove(currentSpline);
            currentSpline = null;
            return;
        }
        currentSpline.PopVertex();
        currentSpline.UpdateMeshes(radius, resolution);
    }

    public void ClearAll()
    {
        foreach (GenericBezierSpline<Vector3D> s in splines)
        {
            s.Clear();
        }
        splines.Clear();
    }

    private struct SplineData
    {
        public Vector2 pivot;
        public Vector4 col;
        public int degree;
    }

    /*public void UpdateDistanceField()
    {
        if (splines == null || splines.Count == 0) return;

        List<Vector2> ctrlPts = new List<Vector2>();
        List<SplineData> splineData = new List<SplineData>();

        foreach (GenericBezierSpline2D c in this.splines)
        {
            if (c.vertexList.Count == 0) continue;

            splineData.Add(
                new SplineData
                {
                    col = c.LineColor,
                    pivot = new Vector2(ctrlPts.Count, (c.vertexList.Count - 1) * c.Degree + 1),
                    degree = c.Degree
                });

            for (int i = 0; i < (c.vertexList.Count - 1); i++)
            {
                ctrlPts.Add(c.vertexList[i]);
                ctrlPts.Add(c.handleList[i * (c.Degree - 1)]);
                if (c.Degree == 3) ctrlPts.Add(c.handleList[i * (c.Degree - 1) + 1]);
            }

            ctrlPts.Add(c.vertexList.Last());
        }

        distanceShader = Resources.Load<ComputeShader>("CurveDistanceCompute");
        distanceKernel = useBlending ? 0 : 1;// distanceShader.FindKernel("PaintCurveDistance");

        if (splineBuffer == null || splineBuffer.count != this.splines.Count)
        {
            splineBuffer?.Release();
            splineBuffer = new ComputeBuffer(this.splines.Count, 7 * sizeof(float));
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
    }*/

    private void OnRenderObject()
    {
        if (renderSplines && !string.IsNullOrEmpty(splinesToRender))
        {
            List<int> indicesToRender = null;

            if (!splinesToRender.Trim().ToLower().Equals("all"))
            {
                try
                {
                    indicesToRender = splinesToRender.Split(',').Select(s => s.Trim().ToLower()).TakeWhile(s => !string.IsNullOrEmpty(s)).Select(s => int.Parse(s)).ToList();
                }
                catch (System.Exception)
                {
                    //Debug.LogError("Invalid string!");
                }
            }

            for (int i = 0; i < splines.Count; i++)
            {
                if (indicesToRender != null && !indicesToRender.Contains(i)) continue;

                GenericBezierSpline<Vector3D> c = splines[i];
                c.RenderCurve = renderCurves;
                c.RenderLine = renderLineSegments;
                c.RenderControlPolygon = renderContolPolygon;
                c.RenderVertices = renderAnchors;
                c.RenderHandles = c.RenderHandleLines = renderHandles;
                c.RenderMiddlePoints = renderMiddlePoints;
                if (c is CubicBezierSpline3D)
                    (c as CubicBezierSpline3D).RenderInflectionPoints = renderInflectionPoints;
                c.Render();
            }
        }
    }

    /*private void OnApplicationQuit()
    {
        splineBuffer?.Release();
        ctrlPtsBuffer?.Release();
    }

    private void OnApplicationFocus(bool focus)
    {
        if (focus) UpdateDistanceField();
    }*/

    private void OnGUI()
    {
        bool buttonClicked = false;

        GUILayout.BeginArea(new Rect(10, 10, 150, 140));
        GUILayout.Label(infoText);
        GUILayout.Space(10);
        if (GUILayout.Button("Update Handles"))
        {
            buttonClicked = true;
            foreach (GenericBezierSpline<Vector3D> s in splines)
            {
                s.UpdateHandles(splineSmoothness, continuity);
                s.UpdateMeshes(radius, resolution);
            }
        }
        if (GUILayout.Button("Toggle Curve Continuity"))
        {
            buttonClicked = true;
            continuity = continuity == GeometricContinuity.G1 ? GeometricContinuity.G2 : GeometricContinuity.G1;
            foreach (GenericBezierSpline<Vector3D> s in splines)
            {
                s.UpdateHandles(splineSmoothness, continuity);
                s.UpdateMeshes(radius, resolution);
            }
        }
        if (GUILayout.Button("Split Curve"))
        {
            buttonClicked = true;
            foreach (GenericBezierSpline<Vector3D> s in splines)
            {
                float t = splitCurveParameter;
                if (splitAtInflectionPoint && s is CubicBezierSpline3D)
                {
                    try
                    {
                        float[] infPts = (s as CubicBezierSpline3D).GetInflectionPointParameters(splitCurveIndex);
                        t = infPts.GroupBy(i => i).OrderByDescending(grp => grp.Count()).Select(grp => grp.Key).First(); /// Gets the most reoccurring inflection point
                    }
                    catch (System.Exception) { }
                }

                s.SplitCurve(splitCurveIndex, t);
                s.UpdateMeshes(radius, resolution);
            }
        }
        if (GUILayout.Button("Cubic to Quadratic"))
        {
            List<GenericBezierSpline<Vector3D>> newSplines = new List<GenericBezierSpline<Vector3D>>();
            buttonClicked = true;
            int index = 0;
            foreach (GenericBezierSpline<Vector3D> s in splines)
            {
                if (s is CubicBezierSpline3D)
                {
                    Color lineColor = Color.HSVToRGB((float)((index + 1) % (nColors + 1)) / nColors, 1f, 1f);
                    Color vertexColor = Color.HSVToRGB((float)((index + 1) % (nColors + 1)) / nColors + (0.3f / (nColors + 1)), 1f, 1f);
                    QuadraticBezierSpline3D newSpline = new QuadraticBezierSpline3D((s as CubicBezierSpline3D), lineColor, vertexColor);
                    newSpline.UpdateMeshes(radius, resolution);
                    newSplines.Add(newSpline);
                }
                index++;
            }
            splines.AddRange(newSplines);
        }
        GUILayout.EndArea();

        //if (buttonClicked) UpdateDistanceField();
    }
}