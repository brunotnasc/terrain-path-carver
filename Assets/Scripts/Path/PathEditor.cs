using System.Collections.Generic;
using System.Linq;
using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

public class PathEditor : MonoBehaviour
{
    public KeyCode popVertexKey = KeyCode.LeftControl;
    public KeyCode completeActionKey = KeyCode.Space;
    public KeyCode abortActionKey = KeyCode.Escape;
    //public KeyCode clearAllKey = KeyCode.F5;
    //public KeyCode createPath = KeyCode.F3;
    //public KeyCode createPath = KeyCode.F3;
    //public KeyCode createPath = KeyCode.F3;

    public System.Action<GenericBezierSpline> OnPathCreated { get; set; }
    public List<GenericBezierSpline> splines = new List<GenericBezierSpline>();

    private GenericBezierSpline currentSpline;
    private PositionSampler positionSampler;

    private enum Action { None, Create, Edit }
    private Action currentAction = Action.None;

    public float anchorSize = 0.5f;

    public float markerRelativeSize = 0.05f;
    public Color markerColor = Color.cyan;
    private RenderableObject marker;
    private string infoText;
    private Camera cam;

    private void Start()
    {
        cam = Camera.main;
        positionSampler = cam.GetComponent<PositionSampler>();
        if (positionSampler == null)
        {
            Debug.LogError("Main camera doesn't have PositionSampler!");
        }

        marker = new RenderableObject(markerColor, true);
        marker.Mesh = RenderableObject.CreateVertexMesh(new List<Vector3> { Vector3.zero }, 1f, 1f, PrimitiveType.Sphere);

    }

    private void Update()
    {
        if (currentAction == Action.None) return;

        DoActionOnKeyUp(AbortAction, abortActionKey);
        DoActionOnKeyUp(CompleteAction, completeActionKey);
        DoActionOnKeyUp(PushVertex, KeyCode.Mouse0);
        DoActionOnKeyUp(PopVertex, KeyCode.Mouse0, popVertexKey);
    }

    private void DoActionOnKeyUp(System.Action action, KeyCode key, KeyCode modKey = KeyCode.None)
    {
        if (Input.GetKeyUp(key) && (modKey == KeyCode.None || Input.GetKey(modKey)))
            action.Invoke();
    }

    public void CreatePathCubic3D(float smoothness, GeometricContinuity g)
    {
        CreatePath(smoothness, g, typeof(CubicBezierSpline3D));
    }

    public void CreatePathQuadratic3D(float smoothness, GeometricContinuity g)
    {
        CreatePath(smoothness, g, typeof(QuadraticBezierSpline3D));
    }

    private void CreatePath(float smoothness, GeometricContinuity g, Type splineType)
    {
        if (currentAction != Action.None)
        {
            throw new Exception("Can't create a new path right now! There is already a path being " +
                (currentAction == Action.Create ? "created." : "edited."));
        }

        Debug.Assert(currentSpline == null, "Current spline should be null!");
        currentSpline = (GenericBezierSpline)Activator.CreateInstance(splineType, smoothness, g);
        currentAction = Action.Create;
    }

    private void AbortAction()
    {
        currentSpline = null;
        currentAction = Action.None;
    }

    public void CompleteAction()
    {
        if (currentAction == Action.None) throw new Exception("No action to complete! (Action.None)!");
        if (currentSpline == null) throw new Exception("Can't complete an action with a null spline!");

        bool isEmpty = currentSpline.vertexList.Count == 0;

        if (currentAction == Action.Create && !isEmpty)
        {
            splines.Add(currentSpline);
            OnPathCreated?.Invoke(currentSpline);
        }

        if (currentAction == Action.Edit && isEmpty)
        {
            splines.Remove(currentSpline);
        }

        currentSpline = null;
        currentAction = Action.None;
    }

    public void PushVertex()
    {
        if (currentAction == Action.None) throw new Exception("Can't push a vertex in an Action.None state!");
        if (currentSpline == null) throw new Exception("Can't push a vertex into a null spline!");

        Vector3 pos = positionSampler.SampleCursorPosition();
        currentSpline.PushVertex(pos);
        currentSpline.UpdateMeshes(anchorSize);
    }

    public void PopVertex()
    {
        if (currentAction == Action.None) throw new Exception("Can't pop a vertex in an Action.None state!");
        if (currentSpline == null) throw new Exception("Can't pop a vertex from a null spline!");

        currentSpline.PopVertex();
        currentSpline.UpdateMeshes(anchorSize);
    }

    public void RenderAll()
    {
        if (currentSpline != null)
        {
            currentSpline.Render();
        }

        foreach (GenericBezierSpline s in splines) s.Render();
    }

    public void DrawGUI()
    {
        GUILayout.Label("Current Action: " + currentAction.ToString());
    }

    private void OnRenderObject()
    {
        if (currentAction != Action.None)
        {
            Vector3 pos = positionSampler.SampleCursorPosition();
            marker.Color = markerColor;
            marker.RenderNow(Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one * CalculateMarkerScale(pos)));

        }
        RenderAll();
    }

    private float CalculateMarkerScale(Vector3 markerPos)
    {
        const float MaxDistance = 500f;
        const float MinRelativeSize = 0.1f;
        float distance = Math.Max(1f, (markerPos - cam.transform.position).magnitude);
        float scaleFactor = MinRelativeSize + (1 - MinRelativeSize) * Utils.Utils.Smoothstep(MaxDistance, 1f, Mathf.Pow(distance, 0.2f));
        return distance * markerRelativeSize * scaleFactor;
    }

    //private void OnValidate()
    //{
    //    if (Application.isPlaying)
    //    {
    //        //foreach (GenericBezierSpline s in splines)
    //        {
    //            //c.UpdateHandles(splineSmoothness, continuity);
    //            //s.UpdateMeshes(vertexSize);
    //        }
    //        //UpdateDistanceField();
    //    }
    //}

    /*
    private void OnApplicationQuit()
    {
        splineBuffer?.Release();
        ctrlPtsBuffer?.Release();
    }

    private void OnApplicationFocus(bool focus)
    {
        if (focus) UpdateDistanceField();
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

    /*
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

            GenericBezierSpline c = splines[i];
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
*/

    /*
private void OnGUI()
{
    bool buttonClicked = false;

    GUILayout.BeginArea(new Rect(10, 10, 150, 140));
    GUILayout.Label(infoText);
    GUILayout.Space(10);
    if (GUILayout.Button("Update Handles"))
    {
        buttonClicked = true;
        foreach (GenericBezierSpline s in splines)
        {
            s.UpdateHandles(splineSmoothness, continuity);
            s.UpdateMeshes(vertexSize);
        }
    }
    if (GUILayout.Button("Toggle Curve Continuity"))
    {
        buttonClicked = true;
        continuity = continuity == GeometricContinuity.G1 ? GeometricContinuity.G2 : GeometricContinuity.G1;
        foreach (GenericBezierSpline s in splines)
        {
            s.UpdateHandles(splineSmoothness, continuity);
            s.UpdateMeshes(vertexSize);
        }
    }
    if (GUILayout.Button("Split Curve"))
    {
        buttonClicked = true;
        foreach (GenericBezierSpline s in splines)
        {
            float t = splitCurveParameter;
            if (splitAtInflectionPoint && s is CubicBezierSpline3D)
            {
                try
                {
                    float[] infPts = (s as CubicBezierSpline3D).GetInflectionPoints(splitCurveIndex);
                    t = infPts.GroupBy(i => i).OrderByDescending(grp => grp.Count()).Select(grp => grp.Key).First(); /// Gets the most reoccurring inflection point
                }
                catch (System.Exception) { }
            }

            s.SplitCurveAt(splitCurveIndex, t);
            s.UpdateMeshes(vertexSize);
        }
    }
    if (GUILayout.Button("Cubic to Quadratic"))
    {
        List<GenericBezierSpline> newSplines = new List<GenericBezierSpline>();
        buttonClicked = true;
        int index = 0;
        foreach (GenericBezierSpline s in splines)
        {
            if (s is CubicBezierSpline3D)
            {
                Color lineColor = Color.HSVToRGB((float)((index + 1) % (nColors + 1)) / nColors, 1f, 1f);
                Color vertexColor = Color.HSVToRGB((float)((index + 1) % (nColors + 1)) / nColors + (0.3f / (nColors + 1)), 1f, 1f);
                QuadraticBezierSpline3D newSpline = new QuadraticBezierSpline3D((s as CubicBezierSpline3D), lineColor, vertexColor);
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
*/
}