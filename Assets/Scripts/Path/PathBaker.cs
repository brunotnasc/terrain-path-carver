using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PathBaker : MonoBehaviour
{
    public Vector4 carvingParameters;
    public Vector4 inclinationParameters;
    public bool useBlending = false;
    public bool useInclination = true;
    public bool analyticalDistance = true;
    public bool averageHeight = true;
    public bool averageRoots = true;
    public float blendFactor = 0.1f;
    public int iterations = 20;
    [Space]
    public bool debugTexture;

    public RenderTexture DisplacementTexture { get; private set; }
    public System.Action<int> OnTextureCreated { get; set; }
    public System.Action OnPathBaked { get; set; }

    private ComputeBuffer controlPointsBuffer;
    private ComputeBuffer hashBuffer;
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

    public void BakePaths(IList<GenericBezierSpline> paths, ProceduralTerrain terrain)
    {
        if (paths == null || paths.Count == 0) return;

        List<QuadraticBezierSpline> quadratic2DPaths = GetAsQuadratic(paths.Where(p => p.isActive));
        SendPathDataToGPU(quadratic2DPaths);
        SendHashDataToGPU(quadratic2DPaths);

        int kernel = (/*isCubic ? 4 : */ 0) | (analyticalDistance /* && !isCubic)*/ ? 2 : 0) | (useBlending ? 1 : 0);
        SetBakeParameters(kernel, terrain);

        int gx = Mathf.CeilToInt(DisplacementTexture.width / 8f);
        int gy = Mathf.CeilToInt(DisplacementTexture.height / 8f);
        pathBakerCompute.Dispatch(kernel, gx, gy, 1);
        OnPathBaked?.Invoke();

        //Debug.Log("Bake");
    }

    private List<QuadraticBezierSpline> GetAsQuadratic(IEnumerable<GenericBezierSpline> paths)
    {
        /// Short way
        return paths.Select(p => p is QuadraticBezierSpline ? p as QuadraticBezierSpline : new QuadraticBezierSpline3D(p as CubicBezierSpline3D)).ToList();
    }

    private void SendPathDataToGPU(IList<QuadraticBezierSpline> paths)
    {
        int bufferSize = paths.Sum(p => p.vertexList.Count + p.handleList.Count);
        List<Vector4> controlPoints = new List<Vector4>(bufferSize);
        foreach (QuadraticBezierSpline p in paths)
        {
            Vector4 offset = new Vector4(p.position.x, p.position.y, p.position.z, 0f);
            controlPoints.AddRange(p.GetControlPoints().Select(c => c + offset));
        }
        Debug.Assert(controlPoints.Count == bufferSize, "Error getting the control points!");
        if (controlPointsBuffer == null || controlPointsBuffer.count != bufferSize)
        {
            controlPointsBuffer?.Release(); /// In case it was not null.
            controlPointsBuffer = new ComputeBuffer(bufferSize, 4 * sizeof(float));
        }
        controlPointsBuffer.SetData(controlPoints);
    }

    /// <summary>
    /// THIS IS A TEMPORARY IMPLEMENTATION. REDO THIS!
    /// </summary>
    /// <param name="curveCount"></param>
    private void SendHashDataToGPU(IList<QuadraticBezierSpline> paths)
    {
        int curveCount = paths.Sum(p => p.CurveCount);

        /// Hash (cells) TODO
        Vector2Int[] hash = new Vector2Int[] { new Vector2Int(0, curveCount) };

        /// Hash Table TODO
        int[] hashTable = new int[curveCount];
        int curveIndex = 0;
        for (int i = 0; i < paths.Count; i++)
        {
            for (int j = 0; j < paths[i].CurveCount; j++)
            {
                int k = curveIndex + j;
                hashTable[k] = i + k * paths[i].Degree;
            }
            curveIndex += paths[i].CurveCount;
        }

        /// Send Hash (cells)
        if (hashBuffer == null || hashBuffer.count != hash.Length)
        {
            hashBuffer?.Release(); /// In case it was not null.
            hashBuffer = new ComputeBuffer(hash.Length, 2 * sizeof(int));
        }
        hashBuffer.SetData(hash);

        /// Send Hash Table
        if (hashTableBuffer == null || hashTableBuffer.count != hashTable.Length)
        {
            hashTableBuffer?.Release(); /// In case it was not null.
            hashTableBuffer = new ComputeBuffer(hashTable.Length, sizeof(int));
        }
        hashTableBuffer.SetData(hashTable);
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
        pathBakerCompute.SetBuffer(kernel, "_Hash", hashBuffer);
        pathBakerCompute.SetBuffer(kernel, "_HashTable", hashTableBuffer);
        pathBakerCompute.SetVector("_TerrainSize", terrain.sizeWorld);
        pathBakerCompute.SetVector("_TargetTex_TexelSize", new Vector4(1f / w, 1f / h, w, h));
        pathBakerCompute.SetVector("_CarvingParameters", carvingParameters);
        pathBakerCompute.SetVector("_InclinationParameters", inclinationParameters);
        pathBakerCompute.SetInt("_HashDim", 1); ///  TODO
        pathBakerCompute.SetInt("_Iterations", iterations);
        //pathBakerCompute.SetFloat("_BlendFactor", blendFactor);
        pathBakerCompute.SetFloat("_UseInclination", useInclination ? 1f : 0f);
        pathBakerCompute.SetFloat("_AvgHeight", averageHeight ? 1f : 0f);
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
        hashBuffer?.Release();
        hashTableBuffer?.Release();
    }

    private bool foldout = true;

    public void DrawGUI()
    {
        foldout = GUIUtils.DoSectionTitle(foldout, "Path Baker");
        if (foldout)
        {
            GUIUtils.DoVectorField(new GUIContent("Carving Parameters:", "x: width | y: smoothing | z: min height blend | w: max height blend"), ref carvingParameters);
            GUIUtils.DoVectorField(new GUIContent("Inclination Parameters:", "x: min | y: max | zw: unused"), ref inclinationParameters);
            //GUIUtils.DoToggleButton(new GUIContent("Use Blending", "Smoothly blends the minimum distances between nearby paths."), ref useBlending);
            GUIUtils.DoToggleButton(new GUIContent("Use Inclination", "Considers the path curvature when baking."), ref useInclination);
            GUIUtils.DoToggleButton(new GUIContent("Average Height", "Averages the height of nearby paths to get a smoother transition."), ref averageHeight);
            GUIUtils.DoToggleButton(new GUIContent("Analytical Distance", "Calculates the distance to the quadratic Bézier curve analyticaly, instead of iterating."), ref analyticalDistance);
            if (!analyticalDistance)
            {
                GUIUtils.DoIntField(new GUIContent("Iterations", "Number of iterations used to calculate the approximate distance to the Bézier curve."), ref iterations);
            }
        }
    }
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