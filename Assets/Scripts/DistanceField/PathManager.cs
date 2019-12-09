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
    public KeyCode updateDistanceFieldKey = KeyCode.D;
    public KeyCode distanceToQuadraticKey = KeyCode.Mouse1;

    //private bool modifier;
    //private bool addToEnd;
    //private bool addToMiddle;
    //private bool removeLast;
    //private bool removeClosest;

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
    public float vertexSize = 0.5f;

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
    public bool isCubic = true;
    public bool analyticalDistance = true;

    [Space]
    public List<GenericBezierSpline> splines = new List<GenericBezierSpline>();

    public string activeSplines = "all";

    private GenericBezierSpline currentSpline;
    private RenderTexture distanceFieldTexture;
    private ComputeBuffer splineBuffer;
    private ComputeBuffer ctrlPtsBuffer;
    private ComputeShader distanceShader;
    private int distanceKernel;
    private string infoText = string.Empty;

    private GameObject mark1;
    //private GameObject mark2;
    //private GameObject mark3;

    private void Start()
    {
        mark1 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        //mark2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        //mark3 = GameObject.CreatePrimitive(PrimitiveType.Cube);

        mark1.transform.localScale *= 0.1f;
        //mark2.transform.localScale *= 0.1f;
        //mark3.transform.localScale *= 0.1f;

        mark1.transform.position = Vector3.one * 20f;
        //mark2.transform.position = Vector3.one * 20f;
        //mark3.transform.position = Vector3.one * 20f;

        mark1.GetComponent<MeshRenderer>().material = RenderableObject.CreateMaterial(Color.white, false);
        //mark2.GetComponent<MeshRenderer>().material = RenderableObject.CreateMaterial(Color.blue, false);
        //mark3.GetComponent<MeshRenderer>().material = RenderableObject.CreateMaterial(Color.green, false);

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

        if (Input.GetKeyUp(updateDistanceFieldKey))
        {
            UpdateDistanceField();
        }

        if (currentSpline == null && Input.GetKeyUp(distanceToQuadraticKey))
        {
            GetDistanceToQuadraticCurve();
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            foreach (GenericBezierSpline c in splines)
            {
                //c.UpdateHandles(splineSmoothness, continuity);
                c.UpdateMeshes(vertexSize);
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

    private Vector2 GetMousePosition()
    {
        Vector2 mPos = Input.mousePosition;
        int w = Screen.width;
        int h = Screen.height;

        if (mPos.x < 0 || mPos.x > w || mPos.y < 0 || mPos.y > h) /// Out of screen bounds
            throw new System.Exception("Mouse cursor out of screen bounds!");

        float projSize = 2f * Camera.main.orthographicSize;
        Vector2 canvasSize = new Vector2(projSize * ((float)w / h), projSize);
        float x = (mPos.x / w) * canvasSize.x - canvasSize.x * 0.5f;
        float y = (mPos.y / h) * canvasSize.y - canvasSize.y * 0.5f;

        return new Vector2(x, y);
    }

    private static Color GetColor(int index, int numColors, float offset = 0f)
    {
        return Color.HSVToRGB((float)(index % (numColors + 1)) / numColors + (offset / (numColors + 1)), 1f, 1f);
    }

    private void PushVertex()
    {
        if (currentSpline == null)
        {
            Color lineColor = GetColor(splines.Count, nColors);
            Color vertexColor = GetColor(splines.Count, nColors, 0.3f);
            if (Input.GetKey(quadraticModifierKey))
            {
                currentSpline = new QuadraticBezierSpline2D(lineColor, vertexColor, splineSmoothness, continuity);
                infoText = "Creating Quadratic Curve";
            }
            else
            {
                currentSpline = new CubicBezierSpline2D(lineColor, vertexColor, splineSmoothness, continuity);
                infoText = "Creating Cubic Curve";
            }
            splines.Add(currentSpline);
        }

        currentSpline.PushVertex(GetMousePosition());
        currentSpline.UpdateMeshes(vertexSize);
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
        currentSpline.UpdateMeshes(vertexSize);
    }

    public void ClearAll()
    {
        foreach (GenericBezierSpline c in splines)
        {
            c.Clear();
        }
        splines.Clear();
    }

    private struct SplineData
    {
        public Vector2 pivot;
        public Vector4 col;
        public int degree;
    }

    public void UpdateDistanceField()
    {
        if (splines == null || splines.Count == 0) return;

        List<Vector2> ctrlPts = new List<Vector2>();
        List<SplineData> splineData = new List<SplineData>();
        List<GenericBezierSpline> activeSplines = GetActiveSplines();
        foreach (GenericBezierSpline s in activeSplines)
        {
            if (s.vertexList.Count == 0) continue;

            //if (c is QuadraticBezierSpline2D)
            //{
            //    s = c;
            //}
            //else
            //{
            //    s = new QuadraticBezierSpline2D(c as CubicBezierSpline2D);
            //}

            splineData.Add(
                new SplineData
                {
                    col = s.LineColor,
                    pivot = new Vector2(ctrlPts.Count, (s.vertexList.Count - 1) * s.Degree + 1),
                    degree = s.Degree
                });

            for (int i = 0; i < (s.vertexList.Count - 1); i++)
            {
                ctrlPts.Add(s.vertexList[i]);
                ctrlPts.Add(s.handleList[i * (s.Degree - 1)]);
                if (s.Degree == 3) ctrlPts.Add(s.handleList[i * (s.Degree - 1) + 1]);
            }

            ctrlPts.Add(s.vertexList.Last());
        }

        distanceShader = Resources.Load<ComputeShader>("CurveDistanceCompute");
        //distanceKernel = useBlending ? 1 : 0;// distanceShader.FindKernel("PaintCurveDistance");

        distanceKernel =
            (useBlending ? 1 : 0) |
            ((!isCubic && analyticalDistance) ? 2 : 0) |
            (isCubic ? 4 : 0);

        Debug.Log("Kernel: " + distanceKernel);

        if (splineBuffer == null || splineBuffer.count != activeSplines.Count)
        {
            splineBuffer?.Release();
            splineBuffer = new ComputeBuffer(activeSplines.Count, 7 * sizeof(float));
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
        distanceShader.SetInt("_SplineCount", activeSplines.Count);
        distanceShader.SetFloat("_Width", dfWidth);
        distanceShader.SetFloat("_Smoothing", dfSmoothingDistance);
        distanceShader.SetFloat("_PolyBlendFactor", curvePolyBlendFactor);
        distanceShader.SetFloat("_ExpBlendFactor", curveExpBlendFactor);
        distanceShader.SetFloat("_Cutoff", cutoffValue);
        distanceShader.SetInt("_Iterations", iterations);

        int gx = Mathf.CeilToInt((float)Screen.width / 8);
        int gy = Mathf.CeilToInt((float)Screen.height / 8);

        ComputeBuffer done = new ComputeBuffer(1, sizeof(float));
        distanceShader.SetBuffer(distanceKernel, "_Done", done);
        float[] ddd = new float[1];
        UnityEngine.Profiling.Profiler.BeginSample("Bezier");
        for (int i = 0; i < 1000; i++)
        {
            distanceShader.Dispatch(distanceKernel, gx, gy, 1);
            done.GetData(ddd);
        }
        UnityEngine.Profiling.Profiler.EndSample();
        done.Release();
    }

    private List<GenericBezierSpline> GetActiveSplines()
    {
        List<int> activeIndices = null;
        if (!activeSplines.Trim().ToLower().Equals("all"))
        {
            try
            {
                activeIndices = activeSplines.Split(',').Select(s => s.Trim().ToLower()).Where(s => !string.IsNullOrEmpty(s)).Select(s => int.Parse(s)).ToList();
            }
            catch (System.Exception)
            {
                Debug.LogError("Invalid active splines string!");
                return splines;
            }
            return splines.Where((s, i) => activeIndices.Contains(i)).ToList();
        }
        else
        {
            return splines;
        }
    }

    private void OnRenderObject()
    {
        if (renderSplines && !string.IsNullOrEmpty(activeSplines))
        {
            List<GenericBezierSpline> activeSplines = GetActiveSplines();
            for (int i = 0; i < activeSplines.Count; i++)
            {
                GenericBezierSpline c = activeSplines[i];
                c.RenderCurve = renderCurves;
                c.RenderLine = renderLineSegments;
                c.RenderControlPolygon = renderContolPolygon;
                c.RenderVertices = renderAnchors;
                c.RenderHandles = c.RenderHandleLines = renderHandles;
                c.RenderMiddlePoints = renderMiddlePoints;
                if (c is CubicBezierSpline2D)
                    (c as CubicBezierSpline2D).RenderInflectionPoints = renderInflectionPoints;
                c.Render();
            }
        }
    }

    private float GetClosestRoot(float[] roots, int curveIndex, GenericBezierSpline spline, Vector3 point)
    {
        if (roots.Length == 0) return -1f;// throw new System.Exception("There are no roots!");

        float minDistance = float.PositiveInfinity;
        float t = -1;

        for (int i = 0; i < roots.Length; i++)
        {
            float distance = (spline.Evaluate(curveIndex, Mathf.Clamp01(roots[i])) - point).sqrMagnitude;
            if (distance < minDistance)
            {
                minDistance = distance;
                t = roots[i];
            }
        }

        return t;
    }

    private void GetDistanceToQuadraticCurve()
    {
        foreach (GenericBezierSpline s in splines)
        {
            float t = splitCurveParameter;
            if (splitAtInflectionPoint && s is QuadraticBezierSpline2D)
            {
                //try
                {
                    Vector2 mousePos = GetMousePosition();

                    mark1.transform.position = mousePos;

                    List<(int, float, Color)> roots = new List<(int, float, Color)>();
                    for (int i = 0; i < (s.vertexList.Count - 1); i++)
                    {
                        float[] r = (s as QuadraticBezierSpline2D).GetCurveRoots(i, mousePos);

                        roots.Add((
                            i,
                            GetClosestRoot(r, i, s, mousePos),
                            GetColor(i, s.vertexList.Count - 1)));


                        //for (int j = 0; j < r.Length; j++)
                        //{
                        //    roots.Add((i, r[j], GetColor(j + 1, nColors, splitCurveParameter * (float)i / (s.vertexList.Count - 1))));
                        //}
                    }

                    //for (int i = 0; i < roots.Count; i++)
                    //{
                    //    Debug.Log(i + " :: " + roots[i]);
                    //}

                    foreach ((int i, float r, Color col) in roots)
                    {
                        Vector2 p = (s as QuadraticBezierSpline2D).Evaluate(i, Mathf.Clamp01(r));
                        Debug.DrawRay(mousePos, p - mousePos, col, 1); /// Gizmos must be activated in the Game window
                    }

                    //mark1.transform.position = roots.Length > 0 ?  : Vector3.one * 20f;
                    //mark2.transform.position = roots.Length > 1 ? (c as QuadraticBezierSpline2D).Evaluate(index, roots[1]) : Vector3.one * 20f;
                    //mark3.transform.position = roots.Length > 2 ? (c as QuadraticBezierSpline2D).Evaluate(index, roots[2]) : Vector3.one * 20f;
                }
                //catch (System.Exception) { }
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
        //if (focus) UpdateDistanceField();
    }

    private void OnGUI()
    {
        bool buttonClicked = false;

        GUILayout.BeginArea(new Rect(10, 10, 150, 140));
        GUILayout.Label(infoText);
        GUILayout.Space(10);
        if (GUILayout.Button("Update Handles"))
        {
            buttonClicked = true;
            foreach (GenericBezierSpline c in splines)
            {
                c.UpdateHandles(splineSmoothness, continuity);
                c.UpdateMeshes(vertexSize);
            }
        }
        if (GUILayout.Button("Toggle Curve Continuity"))
        {
            buttonClicked = true;
            continuity = continuity == GeometricContinuity.G1 ? GeometricContinuity.G2 : GeometricContinuity.G1;
            foreach (GenericBezierSpline c in splines)
            {
                c.UpdateHandles(splineSmoothness, continuity);
                c.UpdateMeshes(vertexSize);
            }
        }
        if (GUILayout.Button("Split Curve"))
        {
            buttonClicked = true;
            foreach (GenericBezierSpline c in splines)
            {
                if (splitAtInflectionPoint && c is CubicBezierSpline2D)
                {
                    /// Times 2 because the curves are being split in two, so the curve index is actually higher
                    try { (c as CubicBezierSpline2D).SplitCurveAtInflectionPoint(splitCurveIndex); }
                    /// If there are no inflection points, split at the middle
                    catch (System.Exception) { c.SplitCurveAt(splitCurveIndex, 0.5f); }
                }
                else
                {
                    c.SplitCurveAt(splitCurveIndex, splitCurveParameter);
                }
                c.UpdateMeshes(vertexSize);
            }
        }
        if (GUILayout.Button("Cubic to Quadratic"))
        {
            List<GenericBezierSpline> newSplines = new List<GenericBezierSpline>();
            buttonClicked = true;
            int index = 0;
            foreach (GenericBezierSpline c in splines)
            {
                if (c is CubicBezierSpline2D)
                {
                    Color lineColor = Color.HSVToRGB((float)((index + 1) % (nColors + 1)) / nColors, 1f, 1f);
                    Color vertexColor = Color.HSVToRGB((float)((index + 1) % (nColors + 1)) / nColors + (0.3f / (nColors + 1)), 1f, 1f);
                    QuadraticBezierSpline2D newSpline = new QuadraticBezierSpline2D((c as CubicBezierSpline2D), lineColor, vertexColor);
                    newSpline.UpdateMeshes(vertexSize);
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
