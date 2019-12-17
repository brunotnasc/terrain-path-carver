using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

public class PathEditor : MonoBehaviour
{
    public GUISkin skin;

    [Header("Keys")]
    public KeyCode pushVertexKey = KeyCode.LeftControl;
    public KeyCode popVertexKey = KeyCode.LeftShift;
    public KeyCode modifierKey = KeyCode.LeftAlt;
    public KeyCode completeActionKey = KeyCode.Space;
    public KeyCode abortActionKey = KeyCode.Escape;

    [Space]
    public float anchorSize = 0.5f;

    [Header("Marker")]
    public float markerRelativeSize = 0.05f;
    public Color markerColor = Color.cyan;

    public Action<GenericBezierSpline> OnPathCreated { get; set; }
    public Action<GenericBezierSpline> OnPathEdited { get; set; }
    public List<GenericBezierSpline> paths = new List<GenericBezierSpline>();
    public GenericBezierSpline currentPath;
    [NonSerialized] public int currentPathIndex;

    private Camera cam;
    private PositionSampler positionSampler;
    private RenderableObject marker;
    private bool discardNextInput;

    private enum Mode { None, Create, Edit }
    private enum Action { None, Push, Pop, Insert, Remove } //, Complete, Abort }

    private Mode currentMode = Mode.None;
    private Action currentAction = Action.None;

    private void Start()
    {
        cam = Camera.main;
        positionSampler = cam.GetComponent<PositionSampler>();
        if (positionSampler == null)
        {
            Debug.LogError("Main camera doesn't have PositionSampler!");
        }

        marker = new RenderableObject(markerColor, true);
        marker.mesh = RenderableObject.CreateVertexMesh(new List<Vector3> { Vector3.zero }, 1f, 1f, PrimitiveType.Sphere);
    }

    private void Update()
    {
        /// Prevents an invalid/mistaken input when the application regains focus.
        if (discardNextInput && (Input.GetKeyUp(KeyCode.Mouse0) || (Input.anyKeyDown && !Input.GetKeyDown(KeyCode.Mouse0))))
        {
            discardNextInput = false;
            return;
        }

        if (currentMode == Mode.None) return;

        DoActionOnKeyUp(TerminateAction, abortActionKey);
        DoActionOnKeyUp(CompleteAction, completeActionKey);

        /// Current Action
        bool modKey = Input.GetKey(modifierKey);
        bool pushKey = Input.GetKey(pushVertexKey);
        bool popKey = Input.GetKey(popVertexKey);
        if (pushKey && !popKey)
            currentAction = modKey ? Action.Insert : Action.Push;
        else if (popKey && !pushKey)
            currentAction = modKey ? Action.Remove : Action.Pop;
        else
        {
            currentAction = Action.None;
            return;
        }

        /// Updates positionSampler.LastSampledPosition
        positionSampler.SampleCursorPosition();

        if (Input.GetKeyUp(KeyCode.Mouse0))
        {
            switch (currentAction)
            {
                case Action.Push: PushVertex(); break;
                case Action.Pop: PopVertex(); break;
                case Action.Insert: InsertVertex(); break;
                case Action.Remove: RemoveVertex(); break;
                default: break;
            }
        }
    }

    //private void LateUpdate()
    //{
    //    Cursor.visible = !(currentAction == Action.Push || currentAction == Action.Insert);
    //}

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
        if (currentMode != Mode.None)
        {
            throw new Exception("Can't create a new path right now! There is already a path being " +
                (currentMode == Mode.Create ? "created." : "edited."));
        }

        Debug.Assert(currentPath == null, "Current spline should be null!");
        currentPath = (GenericBezierSpline)Activator.CreateInstance(splineType, smoothness, g);
        currentMode = Mode.Create;
    }

    private void TerminateAction()
    {
        currentPath = null;
        currentPathIndex = -1;
        currentMode = Mode.None;
        currentAction = Action.None;
        Cursor.visible = true;
    }

    private void CompleteAction()
    {
        if (currentMode == Mode.None) throw new Exception("No action to complete! (Mode.None)!");
        if (currentPath == null) throw new Exception("Can't complete an action with a null path!");

        bool isEmpty = currentPath.vertexList.Count == 0;

        if (currentMode == Mode.Create && !isEmpty)
        {
            paths.Add(currentPath);
            OnPathCreated?.Invoke(currentPath);
        }

        if (currentMode == Mode.Edit && isEmpty)
        {
            paths.Remove(currentPath);
            OnPathEdited?.Invoke(currentPath);
        }

        TerminateAction();
    }

    private void PushVertex()
    {
        CheckIfActionIsValid(Action.Push);
        Vector3 pos = positionSampler.LastSampledPosition;
        currentPath.PushVertex(pos);
        currentPath.UpdateMeshes(anchorSize);
    }

    private void InsertVertex()
    {
        CheckIfActionIsValid(Action.Insert);
        Vector3 pos = positionSampler.LastSampledPosition;
        throw new NotImplementedException();
    }

    private void PopVertex()
    {
        CheckIfActionIsValid(Action.Pop);
        currentPath.PopVertex();
        currentPath.UpdateMeshes(anchorSize);
    }

    private void RemoveVertex()
    {
        CheckIfActionIsValid(Action.Remove);
        throw new NotImplementedException();
    }

    private void CheckIfActionIsValid(Action action)
    {
        string actionName = action.ToString();
        if (currentAction != action)
            throw new Exception("Mismatching Action! Current Action (" + currentAction.ToString() + ") is different from this action (" + actionName + ").");
        if (currentMode == Mode.None)
            throw new Exception("Can't " + actionName + " a vertex in an Mode.None state!");
        if (currentPath == null)
            throw new Exception("Can't " + actionName + " a vertex with a null path!");
    }

    private void RenderAll()
    {
        if (currentPath != null)
        {
            currentPath.Render();
        }

        foreach (GenericBezierSpline s in paths) s.Render();
    }

    public void DrawGUI()
    {
        GUILayout.Label("Current Mode: " + currentMode.ToString());
        GUILayout.Label("Current Action: " + currentAction.ToString());
    }

    private void OnRenderObject()
    {
        if (currentAction == Action.Push || currentAction == Action.Insert)
        {
            Vector3 pos = positionSampler.LastSampledPosition;
            marker.color = markerColor;
            marker.RenderNow(Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one * CalculateMarkerScale(pos)));
        }
        RenderAll();
    }

    private void OnApplicationFocus(bool focus)
    {
        if (focus)
        {
            if (currentMode != Mode.None) Cursor.visible = false;
            discardNextInput = true;
        }
    }

    private float CalculateMarkerScale(Vector3 markerPos)
    {
        const float MinDistance = 5f;
        const float MaxDistance = 500f;
        const float MinRelativeSize = 0.1f;
        float distance = (markerPos - cam.transform.position).magnitude;
        float minSize = MinRelativeSize * markerRelativeSize;
        float factor = MathUtils.Smoothstep(MaxDistance, MinDistance, distance) * (markerRelativeSize - minSize) + minSize;
        return distance * factor;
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

#if UNITY_EDITOR
[CustomEditor(typeof(PathEditor))]
[CanEditMultipleObjects]
public class PathEditorEditor : Editor
{
    private PathEditor pathEditor;
    private bool foldout;

    private void OnEnable()
    {
        pathEditor = target as PathEditor;
    }

    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        GUIStyle bold = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };

        {   /// Current Path
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PrefixLabel("Current Path");
            EditorGUILayout.LabelField(pathEditor.currentPath == null ? "None" : "", bold);
            EditorGUILayout.EndHorizontal();
            DoPathLayout(pathEditor.currentPath);
        }

        {   /// Stored Paths
            EditorGUILayout.Space();
            foldout = EditorGUILayout.Foldout(foldout, "Paths (" + pathEditor.paths.Count + ")", true);
            for (int i = 0; foldout && i < pathEditor.paths.Count; i++)
            {
                GenericBezierSpline s = pathEditor.paths[i];
                EditorGUI.indentLevel++;
                s.isActive = EditorGUILayout.Toggle("Path " + i.ToString(), s.isActive);
                EditorGUI.indentLevel--;
                GUI.enabled = s.isActive;
                DoPathLayout(pathEditor.paths[i]);
                EditorGUILayout.Space();
                GUI.enabled = true;
            }
        }
    }

    private void DoPathLayout(GenericBezierSpline s)
    {
        if (s == null) return;

        DoElementLayout("Curves", ref s.renderCurve, s.curve);
        DoElementLayout("Anchors", ref s.renderVertex, s.vertex);
        DoElementLayout("Handle", ref s.renderHandle, s.handle);
        DoElementLayout("Handle Lines", ref s.renderHandleLine, s.handleLine);
        DoElementLayout("Ctrl Poly", ref s.renderControlPolygon, s.controlPolygon);
        DoElementLayout("Polyline", ref s.renderLine, s.line);
        DoElementLayout("Middle Point", ref s.renderMiddlePoint, s.middlePoint);
        if (s is CubicBezierSpline)
        {
            CubicBezierSpline c = s as CubicBezierSpline;
            DoElementLayout("Reflection Points", ref c.renderInflectionPoint, c.inflectionPoint);
        }
    }

    private void DoElementLayout(string label, ref bool renderField, RenderableObject renderableObj)
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUI.indentLevel++;
        EditorGUILayout.PrefixLabel(label);
        EditorGUI.indentLevel--;
        float w = EditorGUIUtility.currentViewWidth - EditorGUIUtility.labelWidth - 60;
        DoToggle("Render", ref renderField, w * 0.2f);
        DoToggle("Depth", ref renderableObj.depthTest, w * 0.2f);
        DoColor("Color", ref renderableObj.color, w * 0.6f);
        EditorGUILayout.EndHorizontal();
    }

    private static void DoToggle(string label, ref bool field, float width)
    {
        EditorGUILayout.LabelField(label, GUILayout.Width(width - 10));
        field = EditorGUILayout.Toggle(field, GUILayout.Width(10));
        EditorGUILayout.Space();
    }

    private static void DoColor(string label, ref Color field, float width)
    {
        EditorGUILayout.LabelField(label, GUILayout.Width(width * 0.2f));
        field = EditorGUILayout.ColorField(field, GUILayout.Width(width * 0.8f));
        EditorGUILayout.Space();
    }
}
#endif