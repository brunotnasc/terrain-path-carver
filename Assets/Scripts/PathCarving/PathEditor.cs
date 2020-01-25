using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json;
using Utils;

public class PathEditor : MonoBehaviour
{
    #region ENUMS
    public enum Mode { None, Create, Edit }
    public enum Action { None, Push, Pop, Insert, Remove, Complete, Abort }
    #endregion

    [Header("Marker")]
    public float markerRelativeSize = 0.01f;
    public Color markerColor = Color.cyan;

    public System.Action<GenericBezierSpline, Mode, Action> OnAction { get; set; }
    public System.Action<GenericBezierSpline> OnPathCreated { get; set; }
    public System.Action<GenericBezierSpline> OnPathEdited { get; set; }

    public GenericBezierSpline CurrentPath { get; private set; }
    public Mode CurrentMode { get; private set; } = Mode.None;
    public Action CurrentAction { get; private set; } = Action.None;

    private AppGUI appGUI;
    private Camera cam;
    private PositionSampler positionSampler;
    private RenderableObject marker;
    private bool discardNextInput;
    private const float PointSize = 0.5f;
    private const float SampleDistance = 1.0f;

    private void Awake()
    {
        appGUI = FindObjectOfType<AppGUI>();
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

        if (CurrentMode == Mode.None) return;

        DoActionOnKeyUp(AbortAction, appGUI.abortActionKey);
        DoActionOnKeyUp(CompleteAction, appGUI.completeActionKey);

        /// Current Action
        bool modKey = false; //Input.GetKey(appGUI.modifierKey);
        bool pushKey = Input.GetKey(appGUI.pushVertexKey);
        bool popKey = Input.GetKey(appGUI.popVertexKey);
        if (pushKey && !popKey)
            CurrentAction = modKey ? Action.Insert : Action.Push;
        else if (popKey && !pushKey)
            CurrentAction = modKey ? Action.Remove : Action.Pop;
        else
        {
            CurrentAction = Action.None;
            return;
        }

        /// Updates positionSampler.LastSampledPosition
        positionSampler.SampleCursorPosition();

        if (Input.GetKeyUp(KeyCode.Mouse0))
        {
            switch (CurrentAction)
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
        CurrentPath.Bind(new QuadraticBezierSpline3D(0, 0, 0, GeometricContinuity.G0));
    }

    public void CreatePathQuadratic3D(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity g)
    {
        CreatePath(smoothness, maxLateralInclination, inclinationMultiplier, g, typeof(QuadraticBezierSpline3D));
    }

    private void CreatePath(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity g, System.Type pathType)
    {
        if (CurrentMode != Mode.None)
        {
            throw new System.Exception("Can't create a new path right now! There is already a path being " + (CurrentMode == Mode.Create ? "created." : "edited."));
        }
        Debug.Assert(CurrentPath == null, "Current spline should be null!");
        CurrentPath = (GenericBezierSpline)System.Activator.CreateInstance(pathType, smoothness, maxLateralInclination, inclinationMultiplier, g);
        CurrentPath.SetGUIFoldout(true);
        CurrentMode = Mode.Create;
    }

    public void EditPath(GenericBezierSpline path)
    {
        if (CurrentMode != Mode.None)
        {
            throw new System.Exception("Can't edit a path right now! There is already a path being " +
                (CurrentMode == Mode.Create ? "created." : "edited."));
        }
        Debug.Assert(CurrentPath == null, "Current spline should be null!");
        CurrentPath = path;
        CurrentMode = Mode.Edit;
    }

    public void AbortAction()
    {
        CurrentPath.isActive = false;
        OnAction?.Invoke(CurrentPath, CurrentMode, Action.Abort);
        FinalizeAction();
    }

    private void FinalizeAction()
    {
        CurrentPath.SetGUIFoldout(false);
        CurrentPath = null;
        //currentPathIndex = -1;
        CurrentMode = Mode.None;
        CurrentAction = Action.None;
        Cursor.visible = true;
    }

    public void CompleteAction()
    {
        if (CurrentMode == Mode.None) throw new System.Exception("No action to complete! (Mode.None)!");
        if (CurrentPath == null) throw new System.Exception("Can't complete an action with a null path!");

        //bool isEmpty = currentPath.vertexList.Count == 0;

        if (CurrentMode == Mode.Create)// && !isEmpty)
        {
            //paths.Add(currentPath);
            OnPathCreated?.Invoke(CurrentPath);
        }

        if (CurrentMode == Mode.Edit)// && isEmpty)
        {
            //paths.Remove(currentPath);
            OnPathEdited?.Invoke(CurrentPath);
        }

        OnAction?.Invoke(CurrentPath, CurrentMode, Action.Complete);
        FinalizeAction();
    }

    private void PushVertex()
    {
        CheckIfActionIsValid(Action.Push);
        Vector3 pos = positionSampler.LastSampledPosition;
        CurrentPath.PushVertex(pos);
        CurrentPath.UpdateMeshes(PointSize, SampleDistance);
        OnAction?.Invoke(CurrentPath, CurrentMode, Action.Push);
    }

    private void InsertVertex()
    {
        throw new System.NotImplementedException();
        //CheckIfActionIsValid(Action.Insert);
        //Vector3 pos = positionSampler.LastSampledPosition;
        //currentPath.UpdateMeshes(PointSize, SampleDistance);
        //OnAction?.Invoke(currentPath, currentMode, Action.Insert);
    }

    private void PopVertex()
    {
        CheckIfActionIsValid(Action.Pop);
        CurrentPath.PopVertex();
        CurrentPath.UpdateMeshes(PointSize, SampleDistance);
        OnAction?.Invoke(CurrentPath, CurrentMode, Action.Pop);
    }

    private void RemoveVertex()
    {
        throw new System.NotImplementedException();
        //CheckIfActionIsValid(Action.Remove);
        //currentPath.UpdateMeshes(PointSize, SampleDistance);
        //OnAction?.Invoke(currentPath, currentMode, Action.Remove);
    }

    private void CheckIfActionIsValid(Action action)
    {
        string actionName = action.ToString();
        if (CurrentAction != action)
            throw new System.Exception("Mismatching Action! Current Action (" + CurrentAction.ToString() + ") is different from this action (" + actionName + ").");
        if (CurrentMode == Mode.None)
            throw new System.Exception("Can't " + actionName + " a vertex in an Mode.None state!");
        if (CurrentPath == null)
            throw new System.Exception("Can't " + actionName + " a vertex with a null path!");
    }

    private void OnRenderObject()
    {
        if (CurrentAction == Action.Push || CurrentAction == Action.Insert)
        {
            Vector3 pos = positionSampler.LastSampledPosition;
            marker.color = markerColor;
            marker.RenderNow(Matrix4x4.TRS(pos, Quaternion.identity, Vector3.one * CalculateMarkerScale(pos)));
        }

        if (CurrentPath != null)
        {
            CurrentPath.Render();
        }
    }

    private void OnApplicationFocus(bool focus)
    {
        if (focus)
        {
            if (CurrentMode != Mode.None) Cursor.visible = false;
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
        float factor = Utils.MathUtils.Smoothstep(MaxDistance, MinDistance, distance) * (markerRelativeSize - minSize) + minSize;
        return distance * factor;
    }
}