using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PathBaker : MonoBehaviour
{
    public Vector2Int hashDim = new Vector2Int(32, 32);
    public Vector2 carvingParams;
    public Vector2 heightBlendParams;
    public Vector3 inclinationParams;
    public bool carvingEnabled = true;
    public bool useDistanceBlending = false;
    public bool useInclination = true;
    public bool useAnalyticalDistance = true;
    public bool useHeightBlending = true;
    public bool averageRoots = true;
    public bool useSpatialHash = true;
    public float blendFactor = 0.1f;
    //public float curveBoundsExpansion = 0f;
    public int iterations = 20;

    [Space]
    public bool debugTexture;

    public RenderTexture DisplacementTexture { get; private set; }
    public System.Action<int> OnTextureCreated { get; set; }
    public System.Action OnPathBaked { get; set; }

    private ComputeBuffer controlPointsBuffer;
    private ComputeBuffer pivotTableBuffer;
    private ComputeBuffer hashTableBuffer;
    private ComputeShader pathBakerCompute;
    private int clearTextureKernel;

    public void Initialize(int resolution)
    {
        pathBakerCompute = Resources.Load<ComputeShader>("PathBaker");
        clearTextureKernel = pathBakerCompute.FindKernel("ClearTexture");
        CreateTexture(resolution);
    }

    public void CreateTexture(int resolution)
    {
        if (DisplacementTexture == null || DisplacementTexture.width != resolution || DisplacementTexture.height != resolution)
        {
            if (DisplacementTexture != null) DisplacementTexture.Release();
            DisplacementTexture = TextureUtils.CreateRenderTexture(resolution, resolution, RenderTextureFormat.ARGBFloat);
            ClearTexture();
            OnTextureCreated?.Invoke(resolution);
        }
        else
        {
            Debug.Log("Displacement texture already created.");
        }
    }

    public void BakePaths(IEnumerable<GenericBezierSpline> paths, ProceduralTerrain terrain)
    {
        if (paths == null || paths.Count() == 0)
        {
            ClearTexture();
            return;
        }

        if (!carvingEnabled) return;

        List<GenericBezierSpline> quadraticPaths = GetAsQuadratic(paths);
        Rect worldBounds = new Rect(Vector2.zero, terrain.sizeWorld.XZ());
        PathHash.HashData data;
        if (useSpatialHash)
        {
            float curveBoundsExpansion = 2f * (carvingParams.x + carvingParams.y) + 0.1f;
            data = PathHash.CreateHash(quadraticPaths, hashDim, worldBounds, curveBoundsExpansion);
        }
        else
        {
            data = PathHash.DummyHash(quadraticPaths, worldBounds); /// Places everything on a single cell the size of the terrain.
        }
        SendDataToGPU(data);

        int kernel = (/*isCubic ? 4 : */ 0) | (useAnalyticalDistance /* && !isCubic)*/ ? 2 : 0) | (useDistanceBlending ? 1 : 0);
        SetBakeParameters(kernel, terrain);

        int gx = Mathf.CeilToInt(DisplacementTexture.width / 8f);
        int gy = Mathf.CeilToInt(DisplacementTexture.height / 8f);
        pathBakerCompute.Dispatch(kernel, gx, gy, 1);
        OnPathBaked?.Invoke();

        //Debug.Log("Bake");
    }

    private List<GenericBezierSpline> GetAsQuadratic(IEnumerable<GenericBezierSpline> paths)
    {
        /// Short way
        return paths.Select(
            p => p is QuadraticBezierSpline ? p : new QuadraticBezierSpline3D(p as CubicBezierSpline3D) as GenericBezierSpline)
            .ToList();
    }

    private void SendDataToGPU(PathHash.HashData data)
    {
        /// Control Points
        if (controlPointsBuffer == null || controlPointsBuffer.count != data.controlPoints.Length)
        {
            controlPointsBuffer?.Release(); /// In case it was not null.
            controlPointsBuffer = new ComputeBuffer(data.controlPoints.Length, 4 * sizeof(float));
        }
        controlPointsBuffer.SetData(data.controlPoints);

        /// Pivot Table
        if (pivotTableBuffer == null || pivotTableBuffer.count != data.pivotTable.Length)
        {
            pivotTableBuffer?.Release(); /// In case it was not null.
            pivotTableBuffer = new ComputeBuffer(data.pivotTable.Length, 2 * sizeof(int));
        }
        pivotTableBuffer.SetData(data.pivotTable);

        /// Hash Table
        if (hashTableBuffer == null || hashTableBuffer.count != data.hashTable.Length)
        {
            hashTableBuffer?.Release(); /// In case it was not null.
            hashTableBuffer = new ComputeBuffer(data.hashTable.Length, sizeof(int));
        }
        hashTableBuffer.SetData(data.hashTable);

        //pathBakerCompute.SetInts("_HashDim", new int[] { 1, 1 });
        pathBakerCompute.SetInts("_HashDim", new int[] { data.hashDimensions.x, data.hashDimensions.y });
        pathBakerCompute.SetVector("_HashOrigin", data.hashBounds.min);
        pathBakerCompute.SetVector("_HashSize", data.hashBounds.size);
        pathBakerCompute.SetVector("_HashCellSize", data.hashBounds.size / data.hashDimensions);
    }

    private void SetBakeParameters(int kernel, ProceduralTerrain terrain)
    {
        int w = DisplacementTexture.width;
        int h = DisplacementTexture.height;
        Debug.Assert(w == terrain.Heightmap.width && h == terrain.Heightmap.height, "Textures have different resolutions!");

        /// Set shader parameters
        pathBakerCompute.SetTexture(kernel, "_TargetTex", DisplacementTexture);
        pathBakerCompute.SetTexture(kernel, "_HeightMap", terrain.Heightmap);
        pathBakerCompute.SetBuffer(kernel, "_CtrlPts", controlPointsBuffer);
        pathBakerCompute.SetBuffer(kernel, "_PivotTable", pivotTableBuffer);
        pathBakerCompute.SetBuffer(kernel, "_HashTable", hashTableBuffer);
        pathBakerCompute.SetVector("_TerrainSize", terrain.sizeWorld);
        pathBakerCompute.SetVector("_TargetTex_TexelSize", new Vector4(1f / w, 1f / h, w, h));
        pathBakerCompute.SetVector("_CarvingParameters", new Vector4(carvingParams.x, carvingParams.y, heightBlendParams.x, heightBlendParams.y));
        pathBakerCompute.SetVector("_InclinationParameters", inclinationParams);
        pathBakerCompute.SetInt("_Iterations", iterations);
        //pathBakerCompute.SetFloat("_BlendFactor", blendFactor);
        pathBakerCompute.SetFloat("_UseInclination", useInclination ? 1f : 0f);
        pathBakerCompute.SetFloat("_AvgHeight", useHeightBlending ? 1f : 0f);
        //pathBakerCompute.SetFloat("_AvgRoots", averageRoots ? 1f : 0f);

        pathBakerCompute.SetFloat("_DebugSwitch", terrain.TerrainMaterial.GetFloat("_DebugSwitch"));
    }

    public void ClearTexture()
    {
        pathBakerCompute.SetTexture(clearTextureKernel, "_TargetTex", DisplacementTexture);
        int gx = Mathf.CeilToInt(DisplacementTexture.width / 8f);
        int gy = Mathf.CeilToInt(DisplacementTexture.height / 8f);
        pathBakerCompute.Dispatch(clearTextureKernel, gx, gy, 1);
    }

    private void OnApplicationQuit()
    {
        if (DisplacementTexture != null) DisplacementTexture.Release();
        controlPointsBuffer?.Release();
        pivotTableBuffer?.Release();
        hashTableBuffer?.Release();
    }

    #region GUI
    private bool foldout = true;

    public void DrawGUI()
    {
        foldout = GUIUtils.DoSectionTitle(foldout, "Path Baker");
        if (foldout)
        {
            /// Save GUI state
            bool guiChanged = GUI.changed;
            bool guiEnabled = GUI.enabled;
            GUI.changed = false;

            GUIContent c0 = new GUIContent("Baking", "Enables baking the paths on the Displacement Map.");
            GUIContent c1 = new GUIContent("Params:", "x: path width | y: smoothing distance"); /// Carving params
            GUIContent c2 = new GUIContent("Blend Height", "Averages the height of nearby paths to get a smoother transition.");
            GUIContent c3 = new GUIContent("Params:", "x: min | y: max | (xy values are realtive the carving distances)"); /// Height blending params
            GUIContent c4 = new GUIContent("Inclination", "Considers the path curvature when carving.");
            GUIContent c5 = new GUIContent("Params:", "x: min | y: max | z: attenuation | (xy values are realtive the carving distances)"); /// Inclination params
            GUIContent c6 = new GUIContent("Blend Distance", "Smoothly blends the minimum distances between nearby paths.");
            GUIContent c7 = new GUIContent("Factor:", "Factor used to blend the distances."); /// Distance blending factor
            GUIContent c8 = new GUIContent("Analytical", "Calculates the distance to the quadratic Bézier curve analytically, instead of iterating.");
            GUIContent c9 = new GUIContent("Iterations:", "Number of iterations used to calculate the approximate distance to the Bézier curve.");

            GUIContent c10 = new GUIContent("Hash", "Enables spatial hashing for improved performance when baking.");
            GUIContent c11 = new GUIContent("Dim:", "Number of hash cells in each dimension.");

            GUIStyle labelStyle = GUIUtils.AltValueFieldLabelStyle;
            GUIUtils.ValueFieldConfig config0 = new GUIUtils.ValueFieldConfig(true, true, true, true, 0.001f, 2f, 0.1f) { labelStyle = labelStyle };
            GUIUtils.ValueFieldConfig config1 = new GUIUtils.ValueFieldConfig(true, true, true, true, 1, 100, 10) { labelStyle = labelStyle };

            /// Carving Parameters
            DoToggleButtonAndField(c0, ref carvingEnabled, true, () => GUIUtils.DoVectorField(c1, ref carvingParams, labelStyle));
            GUI.enabled = carvingEnabled;
            /// Height Blending
            DoToggleButtonAndField(c2, ref useHeightBlending, true, () => GUIUtils.DoVectorField(c3, ref heightBlendParams, labelStyle));
            /// Inclinations
            DoToggleButtonAndField(c4, ref useInclination, true, () => GUIUtils.DoVectorField(c5, ref inclinationParams, labelStyle));
            /// Spatial Hashing
            DoToggleButtonAndField(c10, ref useSpatialHash, true, () => GUIUtils.DoVectorField(c11, ref hashDim, labelStyle));
            /// Distance Blending
            //DoToggleButtonAndField(c6, ref useDistanceBlending, true, () => GUIUtils.DoFloatField(c7, ref blendFactor, config0));
            /// Distance Calculation
            DoToggleButtonAndField(c8, ref useAnalyticalDistance, false, () => GUIUtils.DoIntField(c9, ref iterations, config1));

            ValidateParameters();
            GUIUtils.CheckGUIChange(GlobalFlags.BakeFlag);

            /// Restore GUI state
            GUI.changed = guiChanged;
            GUI.enabled = guiEnabled;
        }
    }

    private static void DoToggleButtonAndField(GUIContent buttonContent, ref bool toggle, bool enableFieldWhenOn, System.Action doField)
    {
        bool guiEnabled = GUI.enabled;
        GUILayout.BeginHorizontal();
        GUI.enabled &= !(GUIUtils.DoToggleButton(buttonContent, ref toggle, null, GUILayout.Width(160)) ^ enableFieldWhenOn);
        doField.Invoke();
        GUILayout.EndHorizontal();
        GUI.enabled = guiEnabled;
    }

    private void ValidateParameters()
    {
        const float margin = 0.0001f;
        carvingParams.x = Mathf.Clamp(carvingParams.x, 0f, 50f);
        carvingParams.y = Mathf.Clamp(carvingParams.y, 0f, 100f);
        heightBlendParams.x = Mathf.Clamp(heightBlendParams.x, 0f, heightBlendParams.y - margin);
        heightBlendParams.y = Mathf.Clamp(heightBlendParams.y, heightBlendParams.x + margin, 1f);
        inclinationParams.x = Mathf.Clamp(inclinationParams.x, 0f, inclinationParams.y - margin);
        inclinationParams.y = Mathf.Clamp(inclinationParams.y, inclinationParams.x + margin, 1f);
        inclinationParams.z = Mathf.Clamp(inclinationParams.z, 1f, 50f);
        hashDim.x = Mathf.Clamp(hashDim.x, 1, 2048);
        hashDim.y = Mathf.Clamp(hashDim.y, 1, 2048);
    }
    #endregion
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(PathBaker))]
public class PathBakerEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if (Application.isPlaying)
        {
            if (GUILayout.Button("Bake All"))
            {
                PathManager pm = FindObjectOfType<PathManager>();
                pm.BakeAll();
                //ProceduralTerrain pt = FindObjectOfType<ProceduralTerrain>();
                ////(target as PathBaker).BakePath(pm.paths.Take(1).ToList(), pt);
                //(target as PathBaker).BakePaths(pm.paths.Where(p => p is CubicBezierSpline && p.isActive).ToList(), pt);
            }
            if (GUILayout.Button("Reset"))
            {
                (target as PathBaker).ClearTexture();
            }
        }
    }
}
#endif