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

    [Header("Keys")]
    public KeyCode pushVertexKey = KeyCode.LeftControl;
    public KeyCode popVertexKey = KeyCode.LeftShift;
    public KeyCode modifierKey = KeyCode.LeftAlt;
    public KeyCode completeActionKey = KeyCode.Space;
    public KeyCode abortActionKey = KeyCode.Escape;

    [Header("Marker")]
    public float markerRelativeSize = 0.01f;
    public Color markerColor = Color.cyan;

    public System.Action<GenericBezierSpline, Mode, Action> OnAction { get; set; }
    public System.Action<GenericBezierSpline> OnPathCreated { get; set; }
    public System.Action<GenericBezierSpline> OnPathEdited { get; set; }

    //public List<GenericBezierSpline> paths = new List<GenericBezierSpline>();
    public GenericBezierSpline currentPath;
    //[System.NonSerialized] public int currentPathIndex;

    public Rect creationMenuRect = new Rect(10, 10, 100, 100);

    private Camera cam;
    private PositionSampler positionSampler;
    private RenderableObject marker;
    private bool discardNextInput;
    private Mode currentMode = Mode.None;
    private Action currentAction = Action.None;

    private const float PointSize = 0.5f;
    private const float SampleDistance = 1.0f;

    private void Start()
    {
        cam = Camera.main;
        positionSampler = cam.GetComponent<PositionSampler>();
        if (positionSampler == null)
        {
            Debug.LogError("Main camera doesn't have PositionSampler!");
        }

        marker = new RenderableObject(markerColor, true);
        marker.mesh = MeshGenerator.CreatePointMesh(new List<Vector3> { Vector3.zero }, 1f, MeshGenerator.PointShape.Sphere);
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
        bool modKey = false; //Input.GetKey(modifierKey);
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

    public void CreatePathCubic3D(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity g)
    {
        CreatePath(smoothness, maxLateralInclination, inclinationMultiplier, g, typeof(CubicBezierSpline3D));
    }

    public void CreatePathQuadratic3D(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity g)
    {
        CreatePath(smoothness, maxLateralInclination, inclinationMultiplier, g, typeof(QuadraticBezierSpline3D));
    }

    private void CreatePath(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity g, System.Type pathType)
    {
        if (currentMode != Mode.None)
        {
            return;
            //throw new System.Exception("Can't create a new path right now! There is already a path being " + (currentMode == Mode.Create ? "created." : "edited."));
        }
        Debug.Assert(currentPath == null, "Current spline should be null!");
        currentPath = (GenericBezierSpline)System.Activator.CreateInstance(pathType, smoothness, maxLateralInclination, inclinationMultiplier, g);
        currentMode = Mode.Create;
    }

    public void EditPath(GenericBezierSpline path)
    {
        if (currentMode != Mode.None)
        {
            throw new System.Exception("Can't edit a path right now! There is already a path being " +
                (currentMode == Mode.Create ? "created." : "edited."));
        }
        Debug.Assert(currentPath == null, "Current spline should be null!");
        currentPath = path;
        currentMode = Mode.Edit;
    }

    private void AbortAction()
    {
        OnAction?.Invoke(currentPath, currentMode, Action.Abort);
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

        OnAction?.Invoke(currentPath, currentMode, Action.Complete);
        FinalizeAction();
    }

    private void PushVertex()
    {
        CheckIfActionIsValid(Action.Push);
        Vector3 pos = positionSampler.LastSampledPosition;
        currentPath.PushVertex(pos);
        currentPath.UpdateMeshes(PointSize, SampleDistance);
        OnAction?.Invoke(currentPath, currentMode, Action.Push);
    }

    private void InsertVertex()
    {
        CheckIfActionIsValid(Action.Insert);
        Vector3 pos = positionSampler.LastSampledPosition;
        throw new System.NotImplementedException();
        currentPath.UpdateMeshes(PointSize, SampleDistance);
        OnAction?.Invoke(currentPath, currentMode, Action.Insert);
    }

    private void PopVertex()
    {
        CheckIfActionIsValid(Action.Pop);
        currentPath.PopVertex();
        currentPath.UpdateMeshes(PointSize, SampleDistance);
        OnAction?.Invoke(currentPath, currentMode, Action.Pop);
    }

    private void RemoveVertex()
    {
        CheckIfActionIsValid(Action.Remove);
        throw new System.NotImplementedException();
        currentPath.UpdateMeshes(PointSize, SampleDistance);
        OnAction?.Invoke(currentPath, currentMode, Action.Remove);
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

    private bool foldout = true;
    private bool showCreationMenu = false;
    private float newPathSmoothness = 0.5f;
    private float newPathMaxLateralInclination = 1f;
    private float newPathInclinationMultiplier = 1f;
    private GeometricContinuity newPathContinuity = GeometricContinuity.G2;

    public void DrawGUI()
    {
        foldout = GUIUtils.DoSectionTitle(foldout, "Path Editor");
        if (foldout)
        {
            {
                bool guiEnabled = GUI.enabled; /// Save
                GUI.enabled = currentMode != Mode.Create;
                GUIUtils.DoButton("Create New Path", null, () => showCreationMenu = true);
                GUI.enabled = guiEnabled; /// Restore
            }
            GUIUtils.DoHorizontalLabels(new string[] { "Current Mode:", currentMode.ToString() });
            GUIUtils.DoHorizontalLabels(new string[] { "Current Action:", currentAction.ToString() });
        }
    }

    public void DoPathCreationMenu()
    {
        if (!showCreationMenu) return;

        GUI.Box(creationMenuRect, Texture2D.blackTexture);
        GUILayout.BeginArea(creationMenuRect);

        GUILayout.Label("New Path", GUIUtils.BoldLabelStyle);

        GUIUtils.DoFloatField("Smoothness", ref newPathSmoothness);
        GUIUtils.DoFloatField("Max Inclination", ref newPathMaxLateralInclination);
        GUIUtils.DoFloatField("Inclination Multiplier", ref newPathInclinationMultiplier);
        /// TODO: path continuity enum

        GUILayout.BeginHorizontal();
        GUIUtils.DoButton("Create", null, () => showCreationMenu = false);
        GUIUtils.DoButton("Abort", GUIUtils.WarnButtonStyle, () => showCreationMenu = false);
        GUILayout.EndHorizontal();

        GUILayout.EndArea();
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
        const float MinRelativeSize = 0.5f;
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
            EditorUtils.DoPathLayout(pathEditor.currentPath);
        }
    }
}
#endif