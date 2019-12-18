using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;

public class PathEditor : MonoBehaviour
{
    #region ENUMS
    public enum Mode { None, Create, Edit }
    public enum Action { None, Push, Pop, Insert, Remove, Complete, Abort }
    #endregion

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

    public System.Action<GenericBezierSpline, Mode, Action> OnAction { get; set; }
    public System.Action<GenericBezierSpline> OnPathCreated { get; set; }
    public System.Action<GenericBezierSpline> OnPathEdited { get; set; }

    //public List<GenericBezierSpline> paths = new List<GenericBezierSpline>();
    public GenericBezierSpline currentPath;
    //[System.NonSerialized] public int currentPathIndex;

    private Camera cam;
    private PositionSampler positionSampler;
    private RenderableObject marker;
    private bool discardNextInput;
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

        DoActionOnKeyUp(FinalizeAction, abortActionKey);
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

    private void CreatePath(float smoothness, GeometricContinuity g, System.Type pathType)
    {
        if (currentMode != Mode.None)
        {
            throw new System.Exception("Can't create a new path right now! There is already a path being " +
                (currentMode == Mode.Create ? "created." : "edited."));
        }

        Debug.Assert(currentPath == null, "Current spline should be null!");
        currentPath = (GenericBezierSpline)System.Activator.CreateInstance(pathType, smoothness, g);
        currentMode = Mode.Create;
    }

    private void AbortAction()
    {
        OnAction.Invoke(currentPath, currentMode, Action.Abort);
        FinalizeAction();
    }

    private void FinalizeAction()
    {
        currentPath = null;
        //currentPathIndex = -1;
        currentMode = Mode.None;
        currentAction = Action.None;
        Cursor.visible = true;
    }

    private void CompleteAction()
    {
        if (currentMode == Mode.None) throw new System.Exception("No action to complete! (Mode.None)!");
        if (currentPath == null) throw new System.Exception("Can't complete an action with a null path!");

        //bool isEmpty = currentPath.vertexList.Count == 0;

        if (currentMode == Mode.Create)// && !isEmpty)
        {
            //paths.Add(currentPath);
            OnPathCreated?.Invoke(currentPath);
        }

        if (currentMode == Mode.Edit)// && isEmpty)
        {
            //paths.Remove(currentPath);
            OnPathEdited?.Invoke(currentPath);
        }

        OnAction.Invoke(currentPath, currentMode, Action.Complete);
        FinalizeAction();
    }

    private void PushVertex()
    {
        CheckIfActionIsValid(Action.Push);
        Vector3 pos = positionSampler.LastSampledPosition;
        currentPath.PushVertex(pos);
        currentPath.UpdateMeshes(anchorSize);
        OnAction.Invoke(currentPath, currentMode, Action.Push);
    }

    private void InsertVertex()
    {
        CheckIfActionIsValid(Action.Insert);
        Vector3 pos = positionSampler.LastSampledPosition;
        throw new System.NotImplementedException();
        OnAction.Invoke(currentPath, currentMode, Action.Insert);
    }

    private void PopVertex()
    {
        CheckIfActionIsValid(Action.Pop);
        currentPath.PopVertex();
        currentPath.UpdateMeshes(anchorSize);
        OnAction.Invoke(currentPath, currentMode, Action.Pop);
    }

    private void RemoveVertex()
    {
        CheckIfActionIsValid(Action.Remove);
        throw new System.NotImplementedException();
        OnAction.Invoke(currentPath, currentMode, Action.Remove);
    }

    private void CheckIfActionIsValid(Action action)
    {
        string actionName = action.ToString();
        if (currentAction != action)
            throw new System.Exception("Mismatching Action! Current Action (" + currentAction.ToString() + ") is different from this action (" + actionName + ").");
        if (currentMode == Mode.None)
            throw new System.Exception("Can't " + actionName + " a vertex in an Mode.None state!");
        if (currentPath == null)
            throw new System.Exception("Can't " + actionName + " a vertex with a null path!");
    }

    //private void RenderAll()
    //{
    //    if (currentPath != null)
    //    {
    //        currentPath.Render();
    //    }

    //    //foreach (GenericBezierSpline s in paths) s.Render();
    //}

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

        if (currentPath != null)
        {
            currentPath.Render();
        }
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

        /*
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
        */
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