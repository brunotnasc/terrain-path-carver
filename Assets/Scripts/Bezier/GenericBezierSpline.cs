using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using Utils;
using RenderingConfig = RenderableObject.RenderingConfig;

[System.Serializable]
public struct SplineRenderingConfig
{
    public RenderingConfig anchor;
    public RenderingConfig handle;
    public RenderingConfig curve;
    public RenderingConfig handleLine;
    public RenderingConfig controlPolygon;
    public RenderingConfig polyline;
    public RenderingConfig midpoint;
    public RenderingConfig inflectionPoint;
    public RenderingConfig tangent;
    public RenderingConfig normal;
    public RenderingConfig bounds;
}

[System.Serializable]
public struct SplineData
{
    public System.Type type;
    public int degree;
    public GeometricContinuity continuity;
    public float smoothness;
    public float maxLateralInclination;
    public float inclinationMultiplier;
    public Vector4[] controlPoints;
    public SplineRenderingConfig rendering;

    public SplineData(GenericBezierSpline spline)
    {
        type = spline.GetType();
        degree = spline.Degree;
        continuity = spline.continuity;
        smoothness = spline.smoothness;
        maxLateralInclination = spline.maxLateralInclination;
        inclinationMultiplier = spline.inclinationMultiplier;
        controlPoints = spline.GetControlPoints();
        rendering = spline.GetRenderingConfig();
    }
}

[System.Serializable]
public enum GeometricContinuity { G0, G1, G2 };
public enum ProjectionPlane { XZ, XY, YZ };

/// <summary>
/// 
/// </summary>
public abstract class GenericBezierSpline : RenderableLine<Vector4>
{
    /// <summary>
    /// Used for floating point comparisons.
    /// </summary>
    protected const float MY_EPSILON = 0.000001f;

    public Color CurveColor { get => curve.color; set => curve.color = value; }
    public Color ControlPolygonColor { get => controlPolygon.color; set => controlPolygon.color = value; }
    public Color HandleColor { get => handle.color; set => handle.color = value; }
    public Color HandleLineColor { get => handleLine.color; set => handleLine.color = value; }
    public Color MidpointColor { get => midpoint.color; set => midpoint.color = value; }
    public Color TangentColor { get => tangent.color; set => tangent.color = value; }
    public Color NormalColor { get => normal.color; set => normal.color = value; }
    public Color BoundsColor { get => bounds.color; set => bounds.color = value; }

    public int CurveCount { get => vertexList.Count - 1; }

    public readonly int Degree;

    public List<Vector4> handleList = new List<Vector4>();
    public GeometricContinuity continuity;
    public float smoothness;
    public float maxLateralInclination; /// [0 - 1] x 100%
    public float inclinationMultiplier;

    public bool renderCurve = true;
    public bool renderControlPolygon;
    public bool renderHandle;
    public bool renderHandleLine;
    public bool renderMidpoint;
    public bool renderTangent;
    public bool renderNormal;
    public bool renderBounds;

    public RenderableObject curve;
    public RenderableObject controlPolygon;
    public RenderableObject handle;
    public RenderableObject handleLine;
    public RenderableObject midpoint;
    public RenderableObject tangent;
    public RenderableObject normal;
    public RenderableObject bounds;

    #region BINDING 
    /// !!! Temporary fix !!!
    /// The binder is supposed to allow us to create/edit a Cubic curve while showing only its Quadratic equivalent.

    private PathBinder binder;
    public void Bind(QuadraticBezierSpline target)
    {
        target.SetRenderingConfig(GetRenderingConfig());

        if (this is CubicBezierSpline3D && target is QuadraticBezierSpline3D)
        {
            binder = new PathBinder(this as CubicBezierSpline3D, target as QuadraticBezierSpline3D);
        }
        else if (this is CubicBezierSpline2D && target is QuadraticBezierSpline2D)
        {
            binder = new PathBinder(this as CubicBezierSpline2D, target as QuadraticBezierSpline2D);
        }
        else
        {
            throw new System.Exception("Curve binding failed! Incompatible types.");
        }

        binder.UpdateCurve();
        binder.UpdateConfig();
        binder.UpdateMeshes();
    }
    #endregion

    public static GenericBezierSpline CreateSpline(SplineData data)
    {
        GenericBezierSpline spline = (GenericBezierSpline)System.Activator.CreateInstance(data.type, data.smoothness, data.maxLateralInclination, data.inclinationMultiplier, data.continuity);
        spline.SetControlPoints(data.controlPoints);
        spline.SetRenderingConfig(data.rendering);
        return spline;
    }

    protected GenericBezierSpline(float smoothness, float maxLateralInclination, float inclinationMultiplier, int degree, GeometricContinuity continuity) : base()
    {
        if (degree != 2 && degree != 3) throw new System.ArgumentException("Degree must be 2 or 3!");

        Degree = degree;
        this.continuity = continuity;
        this.smoothness = smoothness;
        this.maxLateralInclination = maxLateralInclination;
        this.inclinationMultiplier = inclinationMultiplier;

        curve = new RenderableObject(Color.white, true);
        controlPolygon = new RenderableObject(Color.white, true);
        handle = new RenderableObject(Color.white, true);
        handleLine = new RenderableObject(Color.white, true);
        midpoint = new RenderableObject(Color.white, true);
        tangent = new RenderableObject(Color.white, true);
        normal = new RenderableObject(Color.white, true);
        bounds = new RenderableObject(Color.white, true);
        //UpdateAuxHexColors();

        //if (typeof(T) == typeof(Vector2))
        //{
        //    CanvasPlaneNormal = -Vector3.forward;
        //}
    }

    #region ABSTRACT METHODS
    public abstract Vector4 Evaluate(int curveIndex, float t);

    public abstract void SplitCurveAt(int curveIndex, float t);

    public abstract void GetFrenetFrame(int curveIndex, float t, out Vector3 T, out Vector3 N, out Vector3 B);

    /// <summary>
    /// https://pomax.github.io/bezierinfo/#curvature
    /// </summary>
    /// <param name="curveIndex">Index of the Bézier curve.</param>
    /// <param name="t">The parameter along the curve.</param>
    /// <returns>The signed curvature at the point defined by the parameter <paramref name="t"/>.</returns>
    public abstract float GetCurvature(int curveIndex, float t);

    public abstract Vector3 GetTangent(int curveIndex, float t);

    public abstract Vector3 GetSecondDerivative(int curveIndex, float t);

    public abstract Vector3[] GetCoefficients(int curveIndex);

    public abstract Rect GetRect(int curveIndex);

    public abstract Bounds GetBounds(int curveIndex);

    protected abstract void UpdateHandles(int curveIndex);

    protected abstract void UpdateCurvatures(int curveIndex);
    #endregion

    protected void UpdateCurve(int curveIndex)
    {
        UpdateHandles(curveIndex);
        UpdateCurvatures(curveIndex);
    }

    public Vector3 GetInclination(int curveIndex, float t)
    {
        float c = Evaluate(curveIndex, t).w; /// Curvature
        Vector3 tan = GetTangent(curveIndex, t);
        Vector3 b = Vector3.Cross(tan, Vector3.up); /// Note: Unity is left-handed
        return (b * c + Vector3.up).normalized;
    }

    public Bounds GetBounds()
    {
        Vector3 min = Vector3.positiveInfinity;
        Vector3 max = Vector3.negativeInfinity;
        for (int i = 0; i < CurveCount; i++)
        {
            Bounds curveBounds = GetBounds(i);
            min = Vector3.Min(min, curveBounds.min);
            max = Vector3.Max(max, curveBounds.max);
        }
        Vector3 size = max - min;
        return new Bounds(min + size * 0.5f, size);
    }

    public Rect GetRect()
    {
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        for (int i = 0; i < CurveCount; i++)
        {
            Rect curveRect = GetRect(i);
            min = Vector2.Min(min, curveRect.min);
            max = Vector2.Max(max, curveRect.max);
        }
        return new Rect(min, max - min);
    }

    /// <summary>
    /// Updates all handles.
    /// </summary>
    /// <param name="smoothness">Curve smoothness</param>
    public void UpdateSplineHandles(float smoothness, GeometricContinuity g)
    {
        this.smoothness = smoothness;
        this.continuity = g;

        for (int i = 0; i < CurveCount; i++)
        {
            UpdateHandles(i);
        }

        binder?.UpdateCurve();
    }

    public void UpdateSplineHandles() { UpdateSplineHandles(smoothness, continuity); }

    /// <summary>
    /// Updates all normals.
    /// </summary>
    public void UpdateSplineCurvatures(float maxLateralInclination, float inclinationMultiplier)
    {
        this.maxLateralInclination = maxLateralInclination;
        this.inclinationMultiplier = inclinationMultiplier;

        for (int i = 0; i < CurveCount; i++)
        {
            UpdateCurvatures(i);
        }

        binder?.UpdateCurve();
    }

    public void UpdateSplineCurvatures() { UpdateSplineCurvatures(maxLateralInclination, inclinationMultiplier); }

    /// <summary>
    /// Fills an array with the control points of the curve in the correct sequence --- i.e., ANCHOR_A - HANDLE(S) - ANCHOR_B.
    /// The number of control points depends on the degree of the curve.
    /// </summary>
    /// <param name="curveIndex">Index of the curve from which to return the control points.</param>
    /// <param name="outputArray">Pre-allocated output array. Must have a sufficient length to store all the control points, considering the degree of the curve.</param>
    public void GetControlPoints(int curveIndex, Vector4[] outputArray)
    {
        ValidateCurveIndex(curveIndex);
        Debug.Assert(outputArray != null && outputArray.Length >= (Degree + 1), "Invalid output array!");
        outputArray[0] = vertexList[curveIndex];
        outputArray[1] = handleList[curveIndex * (Degree - 1)];
        if (Degree == 3) outputArray[2] = handleList[curveIndex * 2 + 1];
        outputArray[Degree] = vertexList[curveIndex + 1];
    }

    /// <summary>
    /// Returns an array with the control points of the curve in the correct sequence --- i.e., ANCHOR_A - HANDLE(S) - ANCHOR_B.
    /// The number of control points depends on the degree of the curve.
    /// </summary>
    /// <param name="curveIndex">Index of the curve from which to return the control points.</param>
    /// <returns>Array of ordered control points.</returns>
    public Vector4[] GetControlPoints(int curveIndex)
    {
        Vector4[] controlPoints = new Vector4[Degree + 1];
        GetControlPoints(curveIndex, controlPoints);
        return controlPoints;
    }

    /// <summary>
    /// Returns an array with all the control points of the spline in the correct sequence --- i.e., ANCHOR_0 - HANDLE(S) - ANCHOR_1 - HANDLE(S) - ... - ANCHOR_(n-1).
    /// </summary>
    /// <returns>Array of ordered control points.</returns>
    public Vector4[] GetControlPoints()
    {
        Vector4[] controlPoints = new Vector4[(vertexList.Count + handleList.Count)];
        Vector4[] curvePoints = new Vector4[Degree + 1];
        for (int i = 0; i < CurveCount; i++)
        {
            GetControlPoints(i, curvePoints);
            System.Array.Copy(curvePoints, 0, controlPoints, i * Degree, Degree);
        }
        controlPoints[controlPoints.Length - 1] = vertexList.Last();
        return controlPoints;
    }

    public void SetControlPoints(Vector4[] controlPoints)
    {
        Clear();
        vertexList.AddRange(controlPoints.Where((v, i) => (i % Degree) == 0));
        handleList.AddRange(controlPoints.Where((v, i) => (i % Degree) != 0));
    }

    public Vector2[] GetPlanarProjection(int curveIndex, ProjectionPlane plane)
    {
        System.Func<Vector4, Vector2> GetProjection;
        switch (plane)
        {
            case ProjectionPlane.XZ: GetProjection = VectorExtensions.XZ; break;
            case ProjectionPlane.XY: GetProjection = VectorExtensions.XY; break;
            case ProjectionPlane.YZ: GetProjection = VectorExtensions.YZ; break;
            default: throw new System.Exception("Invalid Projection Plane! " + plane.ToString());
        };
        return GetControlPoints(curveIndex).Select(pt => GetProjection(pt)).ToArray();
    }

    public override void PushVertex(Vector4 vertex)
    {
        vertexList.Add(vertex);
        if (vertexList.Count > 1)
        {
            /// Add placeholder handles, for list allocation purposes.
            for (int i = 0; i < (Degree - 1); i++, handleList.Add(default)) ;
            /// Update the previous Bézier curve (if it exists) and newly create one.
            if (vertexList.Count > 2) UpdateCurve(vertexList.Count - 3); /// Previous
            UpdateCurve(vertexList.Count - 2); /// Current
        }

        binder?.UpdateCurve();
    }

    public override void InsertVertex(int index, Vector4 vertex)
    {
        throw new System.NotImplementedException();

        /// Not tested
        /*
        vertexList.Insert(index, vertex);
        if (vertexList.Count > 1)
        {
            /// Add placeholder handles, for list allocation purposes.
            for (int i = 0; i < (Degree - 1); i++, handleList.Insert(index * (Degree - 1), default)) ;
            /// Update the previous Bézier curve (if it exists), the newly create one, and the next (if it exists).
            if (index > 1) UpdateCurve(index - 2); /// Previous
            UpdateCurve(index - 1); /// Current
            if (index < CurveCount) UpdateCurve(index); /// Next
        }

        binder?.UpdateCurve();
        */
    }

    public override Vector4 PopVertex()
    {
        return RemoveVertex(CurveCount);
    }

    public override Vector4 RemoveVertex(int index)
    {
        if (vertexList.Count == 0) throw new System.InvalidOperationException("Vertex List is empty!");
        Vector3 vertex = vertexList[index];
        vertexList.RemoveAt(index);
        if (vertexList.Count > 0)
        {
            /// Remove handles
            for (int i = 0; i < (Degree - 1) && index > 0; i++, handleList.RemoveAt((index - 1) * (Degree - 1))) ;
            /// Update the previous Bézier curve (if it exists), the newly create one, and the next (if it exists).
            if (index > 1) UpdateCurve(index - 2); /// Previous
            if (index > 0 && index <= CurveCount) UpdateCurve(index - 1); /// Current
            if (index < CurveCount) UpdateCurve(index); /// Next
        }

        binder?.UpdateCurve();

        return vertex;
    }

    public override void Clear()
    {
        vertexList.Clear();
        handleList.Clear();

        binder?.UpdateCurve();
    }

    #region MESHES
    public void UpdateMeshes() { UpdateMeshes(meshPointSize, meshSampleDistance); }

    public override void UpdateMeshes(float pointSize, float sampleDistance)
    {
        //Debug.Log("Update Meshes");

        meshPointSize = pointSize;
        meshSampleDistance = sampleDistance;

        ClearMeshes();

        if (vertexList.Count == 0) return;

        vertex.mesh = MeshGenerator.CreatePointMesh(vertexList, meshPointSize, MeshGenerator.PointShape.Sphere);

        if (CurveCount > 0)
        {
            handle.mesh = MeshGenerator.CreatePointMesh(handleList, meshPointSize * 0.75f, MeshGenerator.PointShape.Sphere);
            midpoint.mesh = MeshGenerator.CreateMidpointMesh(this, meshPointSize * 0.35f);
            line.mesh = MeshGenerator.CreateLineMesh(vertexList);
            handleLine.mesh = MeshGenerator.CreateHandleLineMesh(this);
            controlPolygon.mesh = MeshGenerator.CreateControlPolygonMesh(this);

            if (binder == null)
            {
                const float LineSize = 1f;
                curve.mesh = MeshGenerator.CreateCurveMesh(this, meshSampleDistance);
                tangent.mesh = MeshGenerator.CreateTangentMesh(this, meshSampleDistance, LineSize);
                normal.mesh = MeshGenerator.CreateInclinationMesh(this, meshSampleDistance, LineSize);
                bounds.mesh = MeshGenerator.CreateBoundsMesh(this);
            }
        }

        binder?.UpdateMeshes();
    }

    public virtual void ClearMeshes()
    {
        vertex.mesh = null;
        handle.mesh = null;
        line.mesh = null;
        curve.mesh = null;
        controlPolygon.mesh = null;
        handleLine.mesh = null;
        midpoint.mesh = null;
        tangent.mesh = null;
        normal.mesh = null;
        bounds.mesh = null;
    }
    #endregion

    #region RENDERING
    public override void Render()
    {
        base.Render();
        if (!isActive) return;

        /// Cache
        Matrix4x4 trs = TRS;
        /// Extra offset to avoid Z fighting with the terrain.
        Matrix4x4 trsOffseted = Matrix4x4.TRS(position + new Vector3(0f, 0.05f, 0f), rotation, scale);

        if (renderControlPolygon && controlPolygon.mesh != null) controlPolygon.RenderNow(trs);
        if (renderCurve && curve.mesh != null) curve.RenderNow(trsOffseted);
        if (renderHandleLine && handleLine.mesh != null) handleLine.RenderNow(trs);
        if (renderHandle && handle.mesh != null) handle.RenderNow(trs);
        if (renderMidpoint && midpoint.mesh != null) midpoint.RenderNow(trs);
        if (renderTangent && tangent.mesh != null) tangent.RenderNow(trsOffseted);
        if (renderNormal && normal.mesh != null) normal.RenderNow(trsOffseted);
        if (renderBounds && bounds.mesh != null) bounds.RenderNow(trs);
    }

    public virtual SplineRenderingConfig GetRenderingConfig()
    {
        return new SplineRenderingConfig
        {
            anchor = new RenderingConfig(VertexColor, vertex.depthTest, renderVertex),
            handle = new RenderingConfig(HandleColor, handle.depthTest, renderHandle),
            curve = new RenderingConfig(CurveColor, curve.depthTest, renderCurve),
            handleLine = new RenderingConfig(HandleLineColor, handleLine.depthTest, renderHandleLine),
            controlPolygon = new RenderingConfig(ControlPolygonColor, controlPolygon.depthTest, renderControlPolygon),
            polyline = new RenderingConfig(LineColor, line.depthTest, renderLine),
            midpoint = new RenderingConfig(MidpointColor, midpoint.depthTest, renderMidpoint),
            tangent = new RenderingConfig(TangentColor, tangent.depthTest, renderTangent),
            normal = new RenderingConfig(NormalColor, normal.depthTest, renderNormal),
            bounds = new RenderingConfig(BoundsColor, bounds.depthTest, renderBounds)
        };
    }

    public virtual void SetRenderingConfig(SplineRenderingConfig config)
    {
        /// Don't try to read this. It's not meant for humans.
        VertexColor = config.anchor.color; renderVertex = config.anchor.render; vertex.depthTest = config.anchor.depthTest;
        HandleColor = config.handle.color; renderHandle = config.handle.render; handle.depthTest = config.handle.depthTest;
        CurveColor = config.curve.color; renderCurve = config.curve.render; curve.depthTest = config.curve.depthTest;
        HandleLineColor = config.handleLine.color; renderHandleLine = config.handleLine.render; handleLine.depthTest = config.handleLine.depthTest;
        ControlPolygonColor = config.controlPolygon.color; renderControlPolygon = config.controlPolygon.render; controlPolygon.depthTest = config.controlPolygon.depthTest;
        LineColor = config.polyline.color; renderLine = config.polyline.render; line.depthTest = config.polyline.depthTest;
        MidpointColor = config.midpoint.color; renderMidpoint = config.midpoint.render; midpoint.depthTest = config.midpoint.depthTest;
        TangentColor = config.tangent.color; renderTangent = config.tangent.render; tangent.depthTest = config.tangent.depthTest;
        NormalColor = config.normal.color; renderNormal = config.normal.render; normal.depthTest = config.normal.depthTest;
        BoundsColor = config.bounds.color; renderBounds = config.bounds.render; bounds.depthTest = config.bounds.depthTest;
    }
    #endregion

    #region GUI
    public bool GUIDirty { get; set; } = true;
    private bool foldout;
    private readonly string[] auxHexColors = new string[11];

    public void SetGUIFoldout(bool foldout) { this.foldout = foldout; }

    public void DrawGUI(string label, int id, System.Action deleteAction)
    {
        GUILayout.BeginHorizontal();
        foldout = GUIUtils.DoSectionTitle(foldout, label + " | " + id + " | " + this.GetType().ToString(), GUIUtils.SubsectionTitleStyle);
        GUIUtils.DoToggleButton("Active", ref isActive);
        bool delete = GUIUtils.DoButton("Delete", GUIUtils.WarnButtonStyle, deleteAction);
        GUILayout.EndHorizontal();

        if (delete)
        {
            isActive = false;
            GlobalFlags.SetFlag(GlobalFlags.BakeFlag, true);
            return;
        }

        if (foldout)
        {
            /// Save GUI state
            Color guiColor = GUI.color;
            bool guiEnabled = GUI.enabled;
            bool guiChanged = GUI.changed;
            if (!isActive)
            {
                GUI.color = Color.red;
                GUI.enabled = false;
            }
            GUI.changed = false;

            string[] flags = new string[] { GlobalFlags.BakeFlag, GlobalFlags.UpdateMeshesFlag };
            GlobalFlags.CreateFlag(GlobalFlags.UpdateMeshesFlag);

            /// Carving

            /// Smoothness Parameters
            if (this is CubicBezierSpline) DoContinuity("Continuity:", ref continuity);
            GUIUtils.DoFloatField("Smoothness:", ref smoothness, GUIUtils.Slider(0f, 2f, 0.667f));
            GUIUtils.CheckGUIChange(flags, UpdateSplineHandles);

            /// Inclination Parameters
            GUIUtils.DoFloatField("Maximum Inclination:", ref maxLateralInclination, GUIUtils.Slider(0f, 2f, 1f));
            GUIUtils.DoFloatField("Inclination Multiplier:", ref inclinationMultiplier, GUIUtils.Slider(0f, 100f, 10f));
            GUIUtils.CheckGUIChange(flags, UpdateSplineCurvatures);

            /// Spline Offset
            GUILayout.Space(5);
            GUIUtils.DoVectorField("Offset:", ref position);
            GUIUtils.CheckGUIChange(GlobalFlags.BakeFlag);

            /// Rendering

            /// Mesh Parameters
            GUILayout.Space(5);
            GUIUtils.DoFloatField("Point Size:", ref meshPointSize, GUIUtils.Slider(0.1f, 2f, 0.5f));
            GUIUtils.DoFloatField("Sample Distance:", ref meshSampleDistance, GUIUtils.Slider(0.1f, 25f, 1f));
            GUIUtils.CheckGUIChange(GlobalFlags.UpdateMeshesFlag);

            binder?.UpdateConfig();

            SplineRenderingConfig splineConfig = GetRenderingConfig();
            if (GUIDirty)
            {
                UpdateAuxHexColors(splineConfig);
                GUIDirty = false;
            }
            GUILayout.Space(5);
            DoRenderingConfig("Curve", ref splineConfig.curve, ref auxHexColors[0]);
            DoRenderingConfig("Polyline", ref splineConfig.polyline, ref auxHexColors[1]);
            DoRenderingConfig("Handle Line", ref splineConfig.handleLine, ref auxHexColors[2]);
            DoRenderingConfig("Control Polygon", ref splineConfig.controlPolygon, ref auxHexColors[3]);
            DoRenderingConfig("Bounds", ref splineConfig.bounds, ref auxHexColors[4]);
            DoRenderingConfig("Normal", ref splineConfig.normal, ref auxHexColors[5]);
            DoRenderingConfig("Tangent", ref splineConfig.tangent, ref auxHexColors[6]);
            DoRenderingConfig("Anchor", ref splineConfig.anchor, ref auxHexColors[7]);
            DoRenderingConfig("Handle", ref splineConfig.handle, ref auxHexColors[8]);
            DoRenderingConfig("Midpoint", ref splineConfig.midpoint, ref auxHexColors[9]);
            if (this is CubicBezierSpline) DoRenderingConfig("Inflection Point", ref splineConfig.inflectionPoint, ref auxHexColors[10]);
            GUIUtils.CheckGUIChange(() => SetRenderingConfig(splineConfig));
            GlobalFlags.CheckFlag(GlobalFlags.UpdateMeshesFlag, UpdateMeshes);

            /// Restore GUI state
            GUI.color = guiColor;
            GUI.enabled = guiEnabled;
            GUI.changed = guiChanged;
        }
    }

    private static void DoContinuity(string label, ref GeometricContinuity field)
    {
        string[] names = System.Enum.GetNames(typeof(GeometricContinuity));
        int selected = names.ToList().IndexOf(field.ToString());
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUIUtils.ValueFieldLabelStyle);
        GUIContent[] contents = names.Select(n => new GUIContent(n, "Sets the geometric continuity (G0 not implemented).")).ToArray();
        selected = GUILayout.Toolbar(selected, contents, GUILayout.Width(GUIUtils.ValueFieldStyle.fixedWidth));
        GUILayout.EndHorizontal();
        field = (GeometricContinuity)System.Enum.Parse(typeof(GeometricContinuity), names[selected]);
    }

    private static void DoRenderingConfig(string label, ref RenderingConfig config, ref string auxHexColorString)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label);
        GUIUtils.DoToggleButton("Render", ref config.render);
        GUIUtils.DoToggleButton("Depth", ref config.depthTest);
        GUIUtils.DoColorField(ref config.color, ref auxHexColorString);
        GUILayout.EndHorizontal();
    }

    private void UpdateAuxHexColors(SplineRenderingConfig curveConfig)
    {
        SetAuxHexColor(0, curveConfig.curve.color);
        SetAuxHexColor(1, curveConfig.polyline.color);
        SetAuxHexColor(2, curveConfig.handleLine.color);
        SetAuxHexColor(3, curveConfig.controlPolygon.color);
        SetAuxHexColor(4, curveConfig.bounds.color);
        SetAuxHexColor(5, curveConfig.normal.color);
        SetAuxHexColor(6, curveConfig.tangent.color);
        SetAuxHexColor(7, curveConfig.anchor.color);
        SetAuxHexColor(8, curveConfig.handle.color);
        SetAuxHexColor(9, curveConfig.midpoint.color);
        SetAuxHexColor(10, curveConfig.inflectionPoint.color);
    }

    private void SetAuxHexColor(int index, Color color)
    {
        auxHexColors[index] = "#" + ColorUtility.ToHtmlStringRGBA(color);
    }
    #endregion

    #region UTILS
    protected void ValidateCurveIndex(int curveIndex)
    {
        if (curveIndex < 0 || curveIndex >= CurveCount)
            throw new System.ArgumentException(string.Format("Curve Index ({0}) out of the range [{1}, {2}]!", curveIndex, 0, CurveCount));
    }

    protected void ValidateParameterValue(float t)
    {
        if (t < 0 || t > 1)
            throw new System.ArgumentException(string.Format("Curve Parameter ({0}) out of the range [0, 1]!", t));
    }
    #endregion
}

/// <summary>
/// 
/// </summary>
public abstract class CubicBezierSpline : GenericBezierSpline
{
    public Color InflectionPointColor { get => inflectionPoint.color; set => inflectionPoint.color = value; }

    public bool renderInflectionPoint;

    public readonly RenderableObject inflectionPoint;

    #region CONSTRUCTORS
    protected CubicBezierSpline(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity continuity) : base(smoothness, maxLateralInclination, inclinationMultiplier, 3, continuity)
    {
        inflectionPoint = new RenderableObject(Color.white, true);
    }
    #endregion

    public override Vector4 Evaluate(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector4 p0 = vertexList[curveIndex];
        Vector4 p1 = handleList[curveIndex * 2];
        Vector4 p2 = handleList[curveIndex * 2 + 1];
        Vector4 p3 = vertexList[curveIndex + 1];

        float u = (1f - t);
        return
            u * u * u * p0 + /// (1 - t)^3
            3 * t * u * u * p1 + /// 3t * (1 - t)^2
            3 * t * t * u * p2 + /// 3t^2 * (1 - t)
            t * t * t * p3;  /// t^3
    }

    public override void GetFrenetFrame(int curveIndex, float t, out Vector3 T, out Vector3 N, out Vector3 B)
    {
        throw new System.NotImplementedException();
    }

    public override float GetCurvature(int curveIndex, float t)
    {
        Vector2[] coefs = GetCoefficients(curveIndex).Select(coef => coef.XZ()).ToArray(); /// XZ plane
        Vector2 dt = (3f * coefs[0] * t + 2f * coefs[1]) * t + coefs[2]; /// f'(t) = 3At^2 + 2Bt + C
        Vector2 ddt = 6f * coefs[0] * t + 2f * coefs[1]; /// f''(t) = 6At + 2B
        float m = dt.magnitude;
        float c = Utils.MathUtils.Cross2D(dt, ddt) / (m * m * m) * inclinationMultiplier;
        return Mathf.Sign(c) * Mathf.Min(Mathf.Abs(c), maxLateralInclination);
    }

    public override Vector3 GetTangent(int curveIndex, float t)
    {
        Vector3[] coefs = GetCoefficients(curveIndex);
        Vector3 tan = (3f * coefs[0] * t + 2f * coefs[1]) * t + coefs[2]; /// f'(t) = 3At^2 + 2Bt + C /// tangent
        return tan.normalized;
    }

    public override Vector3 GetSecondDerivative(int curveIndex, float t)
    {
        Vector3[] coefs = GetCoefficients(curveIndex);
        Vector3 ddt = 6f * coefs[0] * t + 2f * coefs[1]; /// f''(t) = 6At + 2B second derivative
        return ddt.normalized;
    }

    //protected override Vector3 GetNormal(int curveIndex, float t)
    //{
    //    Vector3[] coefs = GetCoefficients(curveIndex);
    //    Vector3 dt = (3f * coefs[0] * t + 2f * coefs[1]) * t + coefs[2]; /// f'(t) = 3At^2 + 2Bt + C /// tangent
    //    Vector3 ddt = 6f * coefs[0] * t + 2f * coefs[1]; /// f''(t) = 6At + 2B
    //    Vector3 s = Vector3.Cross(dt, ddt).normalized;
    //    return s;
    //}

    public override Vector3[] GetCoefficients(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];
        return GetCoefficients(p0, p1, p2, p3);
    }

    protected Vector3[] GetCoefficients(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        Vector3 coefA = 3 * (p1 - p2) + p3 - p0;
        Vector3 coefB = 3 * (p0 - 2 * p1 + p2);
        Vector3 coefC = 3 * (p1 - p0);
        return new Vector3[] { coefA, coefB, coefC, p0 };
    }

    /// <summary>
    /// http://www.caffeineowl.com/graphics/2d/vectorial/cubic-inflexion.html
    /// </summary>
    protected float[] GetInflectionPoints(Vector2 coefA, Vector2 coefB, Vector2 coefC)
    {
        /// f'(t) X f''(t) = 0   =>   At^2 + Bt + C = 0
        float A = 6 * Utils.MathUtils.Cross2D(coefB, coefA); ///(coefA.y * coefB.x - coefA.x * coefB.y);
        float B = 6 * Utils.MathUtils.Cross2D(coefC, coefA); ///(coefA.y * coefC.x - coefA.x * coefC.y);
        float C = 2 * Utils.MathUtils.Cross2D(coefC, coefB); ///(coefB.y * coefC.x - coefB.x * coefC.y);

        if (Mathf.Abs(A) < MY_EPSILON) throw new System.Exception("Curve doesn't have roots! (A == 0)");

        float delta = B * B - 4 * A * C;

        if (delta < 0) throw new System.Exception("Curve doesn't have real roots! (delta < 0)");
        /// if delta == 0, the curve forms a cusp/corner

        float deltaSqrt = Mathf.Sqrt(delta);
        float r1 = (-1 * B - deltaSqrt) / (2 * A);
        float r2 = (-1 * B + deltaSqrt) / (2 * A);
        r1 = (r1 <= 0 || r1 >= 1) ? -1 : r1;
        r2 = (r2 <= 0 || r2 >= 1) ? -1 : r2;

        if (r1 < 0 && r2 < 0) throw new System.Exception("Curve doesn't have roots in the interval ]0,1[!");

        List<float> infPts = new List<float>();
        if (r1 > 0) infPts.Add(r1);
        if (r2 > 0 && delta > MY_EPSILON) infPts.Add(r2); /// Excludes a repeated root
        return infPts.ToArray();
    }

    public abstract float[] GetInflectionPoints(int curveIndex);

    protected override void UpdateHandles(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 first = vertexList[curveIndex];
        Vector3 second = vertexList[curveIndex + 1];
        Vector3 prev = curveIndex > 0 ? vertexList[curveIndex - 1] : default;
        Vector3 next = curveIndex < (vertexList.Count - 2) ? vertexList[curveIndex + 2] : default;

        Vector3 lineSeg = second - first;
        Vector3 prevDir = curveIndex > 0 ? (first - prev) : lineSeg;
        Vector3 nextDir = curveIndex < (vertexList.Count - 2) ? (next - second) : lineSeg;

        float prevHandleDistance = (continuity == GeometricContinuity.G2 && curveIndex > 0) ?
            (first - prev).magnitude * smoothness * 0.5f :
            float.PositiveInfinity;
        float nextHandleDistance = (continuity == GeometricContinuity.G2 && curveIndex < (vertexList.Count - 2)) ?
            (next - second).magnitude * smoothness * 0.5f :
            float.PositiveInfinity;

        float handleDistance = lineSeg.magnitude * smoothness * 0.5f;
        handleList[curveIndex * 2] = first + (lineSeg + prevDir).normalized * Mathf.Min(prevHandleDistance, handleDistance);
        handleList[curveIndex * 2 + 1] = second - (lineSeg + nextDir).normalized * Mathf.Min(nextHandleDistance, handleDistance);
    }

    protected override void UpdateCurvatures(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4 p0 = vertexList[curveIndex];
        Vector4 p1 = handleList[curveIndex * 2];
        Vector4 p2 = handleList[curveIndex * 2 + 1];
        Vector4 p3 = vertexList[curveIndex + 1];

        float c0 = GetCurvature(curveIndex, 0f);
        float c1 = GetCurvature(curveIndex, 1f / 3f);
        float c2 = GetCurvature(curveIndex, 2f / 3f);
        float c3 = GetCurvature(curveIndex, 1f);

        {
            /// Forces the first and last vertices in a spline to be flat
            if (curveIndex == 0) c0 = 0f;
            if (curveIndex == (CurveCount - 1)) c3 = 0f;
        }

        if (curveIndex > 0)
        {
            float cPrev = GetCurvature(curveIndex - 1, 1f);
            float wPrev = 1;// (vertexList[curveIndex] - vertexList[curveIndex - 1]).XZ().magnitude;
            float w0 = 1;// (vertexList[curveIndex + 1] - vertexList[curveIndex]).XZ().magnitude;
            c0 = (c0 * w0 + cPrev * wPrev) / (w0 + wPrev);
        }

        /// Set curvatures
        p0.w = c0;
        p1.w = c1;
        p2.w = c2;
        p3.w = c3;

        /// Update control points
        vertexList[curveIndex] = p0;
        handleList[curveIndex * 2] = p1;
        handleList[curveIndex * 2 + 1] = p2;
        vertexList[curveIndex + 1] = p3;
    }

    /// <summary>
    /// Splits the curve at its inflection point. If the curve has two inflection points, their average is used.
    /// NOTE: for 3D curves, only the inflection points in the XZ plane are considered.
    /// </summary>
    /// <param name="curveIndex">Index of the curve to be split.</param>
    /// <returns>The number of splits.</returns>
    public abstract int SplitCurveAtInflectionPoint(int curveIndex);

    /// <summary>
    /// Splits the curve at the position defined by the parameter <paramref name="t"/>, with <paramref name="t"/> in the range [0, 1]. Creates one new anchor/vertex and two new handles.
    /// </summary>
    /// <param name="curveIndex">Index of the curve to be split.</param>
    /// <param name="t">Parameter where the curve will be split.</param>
    public override void SplitCurveAt(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);
        ValidateParameterValue(t);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex * 2];
        Vector3 p2 = handleList[curveIndex * 2 + 1];
        Vector3 p3 = vertexList[curveIndex + 1];
        float u = (1 - t);
        Vector3 q0 = p0 * u + t * p1;
        Vector3 q1 = p2 * u + t * p3;
        Vector3 r0 = p0 * u * u + 2 * t * u * p1 + t * t * p2;
        Vector3 r1 = p1 * u * u + 2 * t * u * p2 + t * t * p3;
        Vector4 s = Evaluate(curveIndex, t);

        int newCurveIndex = curveIndex + 1;
        /// Splitter vertex
        vertexList.Insert(newCurveIndex, s);
        /// First curve new handles
        handleList[curveIndex * 2] = q0;
        handleList[curveIndex * 2 + 1] = r0;
        /// Second curve new handles
        handleList.Insert(newCurveIndex * 2, r1);
        handleList.Insert(newCurveIndex * 2 + 1, q1);
    }

    #region MESHES
    public override void UpdateMeshes(float pointSize, float sampleDistance)
    {
        base.UpdateMeshes(pointSize, sampleDistance);
        if (CurveCount > 0)
        {
            inflectionPoint.mesh = MeshGenerator.CreateInflectionPointMesh(this, pointSize * 0.35f);
        }
    }

    public override void ClearMeshes()
    {
        base.ClearMeshes();
        inflectionPoint.mesh = null;
    }
    #endregion

    #region RENDERING
    public override void Render()
    {
        base.Render();
        if (!isActive) return;
        if (renderInflectionPoint && inflectionPoint.mesh != null) inflectionPoint.RenderNow(TRS);
    }

    public override SplineRenderingConfig GetRenderingConfig()
    {
        SplineRenderingConfig config = base.GetRenderingConfig();
        config.inflectionPoint = new RenderingConfig(InflectionPointColor, inflectionPoint.depthTest, renderInflectionPoint);
        return config;
    }

    public override void SetRenderingConfig(SplineRenderingConfig config)
    {
        base.SetRenderingConfig(config);
        InflectionPointColor = config.inflectionPoint.color; renderInflectionPoint = config.inflectionPoint.render; inflectionPoint.depthTest = config.inflectionPoint.depthTest;
    }
    #endregion

    #region GUI
    #endregion
}

/// <summary>
/// 
/// </summary>
public abstract class QuadraticBezierSpline : GenericBezierSpline
{
    #region CONSTRUCTORS
    protected QuadraticBezierSpline(float smoothness, float maxLateralInclination, float inclinationMultiplier, GeometricContinuity continuity) : base(smoothness, maxLateralInclination, inclinationMultiplier, 2, continuity) { }

    protected QuadraticBezierSpline(CubicBezierSpline cubicSpline) : this(cubicSpline.smoothness, cubicSpline.maxLateralInclination, cubicSpline.inclinationMultiplier, cubicSpline.continuity)
    {
        ConvertCubicToQuadratic(cubicSpline);
        SetRenderingConfig(cubicSpline.GetRenderingConfig());
        //UpdateCurvatures(maxLateralInclination, inclinationMultiplier);
        isActive = cubicSpline.isActive;
        position = cubicSpline.position;
        rotation = cubicSpline.rotation;
        scale = cubicSpline.scale;
        meshPointSize = cubicSpline.meshPointSize;
        meshSampleDistance = cubicSpline.meshSampleDistance;
    }
    #endregion

    public abstract void ConvertCubicToQuadratic(CubicBezierSpline cubicSpline);

    /// <summary>
    /// Calculates and returns a new handle position that maintains the direction and orientation of both tangents. If that is not possible, an Exception is thrown.
    /// </summary>
    /// <param name="p0">First anchor.</param>
    /// <param name="p1">First handle.</param>
    /// <param name="p2">Second handle.</param>
    /// <param name="p3">Second anchor.</param>
    /// <returns>New handle.</returns>
    protected Vector2 DeriveHandleFromCubicCurve2D(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3)
    {
        Vector2 A = p1 - p0; /// First tangent
        Vector2 B = p3 - p2; /// Second tangent
        Vector2 C = p3 - p0; /// Line segment between anchors
        float AxB = Utils.MathUtils.Cross2D(A, B);
        float AxC = Utils.MathUtils.Cross2D(A, C);

        if (Mathf.Abs(AxB) < MY_EPSILON) /// Tangents are parallel
        {
            if (Mathf.Abs(AxC) > MY_EPSILON) /// And NOT coincident
                throw new System.Exception("Can't derive handle from cubic curve! Tagents are parallel and not coincident.");

            /// If AdC > 0, A points towards the last control point (p3). Basically, this tells us if the second tangent is "in front or behind" the first.
            float AdC = Vector2.Dot(A, C);
            /// If AdB > 0, A and B have the same orientation
            float AdB = Vector2.Dot(A, B);

            if (AdC < 0 && AdB > 0)
                /// In this case, the tangents have the same orientation, but, since p3 is behind the first tangent, we can't derive a new handle without reversing at least one of the tangents, what would break the curve continuity.
                throw new System.Exception("Can't derive handle from cubic curve! Some tagent would be reversed.");

            if (AdB > 0) return p0 + 0.5f * C; /// Same orientation; B in front of A.
            if (AdC > 0) return p2; /// Opposite orientation; B in front of A.
            if (AdC > 0) return p1; /// Opposite orientation; B behind A.

            throw new System.Exception("Something went wrong!");
        }
        else
        {
            float v = AxC / AxB;
            float u = (C.x - v * B.x) / A.x;

            const float Threshold = MY_EPSILON; /// Use values >= 0
            if (u < Threshold || v < Threshold)
                /// Accepting values near zero may result in null tangents. Increasing the Threshold value will prevent that, but the method may fail more often.
                throw new System.Exception("Can't derive handle from cubic curve! Tangents don't intersect.");

            return p0 + u * A; /// Intersection between A and B.
        }
    }

    public override Vector4 Evaluate(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);
        Vector4 p0 = vertexList[curveIndex];
        Vector4 p1 = handleList[curveIndex];
        Vector4 p2 = vertexList[curveIndex + 1];

        float u = (1f - t);
        return
            u * u * p0 + /// (1 - t)^2
            2 * t * u * p1 + /// 2t * (1 - t)
            t * t * p2;  /// t^2
    }

    public override void GetFrenetFrame(int curveIndex, float t, out Vector3 T, out Vector3 N, out Vector3 B)
    {
        throw new System.NotImplementedException();
    }

    public override float GetCurvature(int curveIndex, float t)
    {
        Vector2[] coefs = GetCoefficients(curveIndex).Select(coef => coef.XZ()).ToArray(); /// XZ plane
        Vector2 dt = 2f * coefs[0] * t + coefs[1]; /// f'(t) = 2At + B
        Vector2 ddt = 2f * coefs[0]; /// f''(t) = 2A
        float m = dt.magnitude;
        float c = Utils.MathUtils.Cross2D(dt, ddt) / (m * m * m) * inclinationMultiplier;
        return Mathf.Sign(c) * Mathf.Min(Mathf.Abs(c), maxLateralInclination);
    }

    public override Vector3 GetTangent(int curveIndex, float t)
    {
        Vector3[] coefs = GetCoefficients(curveIndex);
        Vector3 tan = 2f * coefs[0] * t + coefs[1]; /// f'(t) = 2At + B /// tangent
        return tan.normalized;
    }

    public override Vector3 GetSecondDerivative(int curveIndex, float t)
    {
        Vector3[] coefs = GetCoefficients(curveIndex);
        Vector3 ddt = 2f * coefs[0]; /// f'(t) = 2A /// second derivative
        return ddt.normalized;
    }

    //protected override Vector3 GetNormal(int curveIndex, float t)
    //{
    //    Vector3[] coefs = GetCoefficients(curveIndex);
    //    Vector2 dt = 2f * coefs[0] * t + coefs[1]; /// f'(t) = 2At + B
    //    Vector2 ddt = 2f * coefs[0]; /// f''(t) = 2A
    //    Vector3 s = Vector3.Cross(dt, ddt).normalized;
    //    return Vector3.Cross(s, dt.normalized);
    //}

    public override Vector3[] GetCoefficients(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex];
        Vector3 p2 = vertexList[curveIndex + 1];

        Vector3 coefA = p0 - 2 * p1 + p2;
        Vector3 coefB = 2 * (p1 - p0);

        return new Vector3[] { coefA, coefB, p0 };
    }

    protected override void UpdateHandles(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 first = vertexList[curveIndex];
        Vector3 second = vertexList[curveIndex + 1];
        Vector3 next = curveIndex < (vertexList.Count - 2) ? vertexList[curveIndex + 2] : default;

        Vector3 lineSeg = (second - first);
        Vector3 prevDir = curveIndex > 0 ? (first - handleList[curveIndex - 1].XYZ()) : lineSeg;
        Vector3 nextDir = curveIndex < (vertexList.Count - 2) ? (next - 2 * second + first) : lineSeg;

        float handleCollapsingFactor = Mathf.Max(0.25f, Mathf.Abs(Vector2.Dot(prevDir, nextDir)) / (prevDir.magnitude * nextDir.magnitude));
        float handleDistance = lineSeg.magnitude * smoothness * handleCollapsingFactor;
        handleList[curveIndex] = first + prevDir.normalized * handleDistance;

        //UpdateNormals(curveIndex);
    }

    protected override void UpdateCurvatures(int curveIndex)
    {
        ValidateCurveIndex(curveIndex);
        Vector4 p0 = vertexList[curveIndex];
        Vector4 p1 = handleList[curveIndex];
        Vector4 p2 = vertexList[curveIndex + 1];

        float c0 = GetCurvature(curveIndex, 0f);
        float c1 = GetCurvature(curveIndex, 0.5f);
        float c2 = GetCurvature(curveIndex, 1f);

        {
            /// Forces the first and last vertices in a spline to be flat
            if (curveIndex == 0) c0 = 0f;
            if (curveIndex == (CurveCount - 1)) c2 = 0f;
        }

        if (curveIndex > 0)
        {
            float cPrev = GetCurvature(curveIndex - 1, 1f);
            float wPrev = 1;// (vertexList[curveIndex] - vertexList[curveIndex - 1]).XZ().magnitude;
            float w0 = 1;// (vertexList[curveIndex + 1] - vertexList[curveIndex]).XZ().magnitude;
            c0 = (c0 * w0 + cPrev * wPrev) / (w0 + wPrev);
        }

        /// Set curvatures
        p0.w = c0;
        p1.w = c1;
        p2.w = c2;

        /// Update control points
        vertexList[curveIndex] = p0;
        handleList[curveIndex] = p1;
        vertexList[curveIndex + 1] = p2;
    }

    public override void SplitCurveAt(int curveIndex, float t)
    {
        ValidateCurveIndex(curveIndex);

        Vector3 p0 = vertexList[curveIndex];
        Vector3 p1 = handleList[curveIndex];
        Vector3 p2 = vertexList[curveIndex + 1];
        float u = (1 - t);
        Vector3 q0 = p0 * u + t * p1;
        Vector3 q1 = p1 * u + t * p2;
        Vector3 s = Evaluate(curveIndex, t);

        int newCurveIndex = curveIndex + 1;
        /// Splitter vertex
        vertexList.Insert(newCurveIndex, s);
        /// First curve new handle
        handleList[curveIndex] = q0;
        /// Second curve new handle
        handleList.Insert(newCurveIndex, q1);
    }
}