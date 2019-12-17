using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PathBaker : MonoBehaviour
{
    public Vector4 carvingTransition;

    public bool useBlending = true;
    public bool analyticalDistance = true;

    //public int measurementIterations = 1;

    //public ProceduralTerrain Terrain { get; private set; }

    //public RenderTexture DisplacementTexture { get; private set; }

    private ComputeShader pathBakerCompute;
    //private int bakePathKernel;
    private int resetTextureKernel;
    //private ComputeBuffer checkEndBuffer;
    //private float[] checkEndArray;

    private ComputeBuffer controlPointsBuffer;

    public System.Action OnTextureUpdated { get; set; }

    //public bool debugTexture;

    //private void OnValidate()
    //{
    //    if (Application.isPlaying && Terrain != null)
    //    {
    //        Vector4 current = Terrain.TerrainMaterial.GetVector("_CarvingTransition");

    //        if (!current.Equals(carvingTransition))
    //        {
    //            BakePath();
    //        }
    //    }
    //}

    //public void Initialize(ProceduralTerrain terrain)
    //{
    //    //Terrain = terrain;
    //    Initialize();
    //}

    private void Initialize()
    {
        pathBakerCompute = Resources.Load<ComputeShader>("PathBaker");
        //bakePathKernel = //pathBakerCompute.FindKernel("BakePath");
        resetTextureKernel = pathBakerCompute.FindKernel("ResetTexture");
        //checkEndBuffer = new ComputeBuffer(1, sizeof(float));
        //checkEndArray = new float[1] { -1 };
        //checkEndBuffer.SetData(checkEndArray);
        //carvingTransition = Terrain.TerrainMaterial.GetVector("_CarvingTransition");
        //CreateTexture();
    }

    public void BakePath(IList<GenericBezierSpline> paths, RenderTexture displacementTexture)
    {
        List<QuadraticBezierSpline2D> quadratic2DPaths = GetAsQuadratic2D(paths);
        SendPathDataToGPU(quadratic2DPaths);

        int kernel = (/*isCubic ? 4 : */ 0) | (analyticalDistance /* && !isCubic)*/ ? 2 : 0) | (useBlending ? 1 : 0);

        pathBakerCompute.SetBuffer(kernel, "_SplineBuffer", splineBuffer);
        pathBakerCompute.SetBuffer(kernel, "_CtrlPtsBuffer", ctrlPtsBuffer);
        pathBakerCompute.SetTexture(kernel, "_DistanceTexture", distanceFieldTexture);
        pathBakerCompute.SetVector("_Resolution", new Vector2(Screen.width, Screen.height));
        pathBakerCompute.SetVector("_CanvasSize", new Vector2(Camera.main.orthographicSize * 2f * Camera.main.aspect, Camera.main.orthographicSize * 2f));
        pathBakerCompute.SetInt("_SplineCount", paths.Count);
        pathBakerCompute.SetFloat("_Width", dfWidth);
        pathBakerCompute.SetFloat("_Smoothing", dfSmoothingDistance);
        pathBakerCompute.SetFloat("_PolyBlendFactor", curvePolyBlendFactor);
        pathBakerCompute.SetFloat("_ExpBlendFactor", curveExpBlendFactor);
        pathBakerCompute.SetFloat("_Cutoff", cutoffValue);
        pathBakerCompute.SetInt("_Iterations", iterations);

        int gx = Mathf.CeilToInt((float)Screen.width / 8);
        int gy = Mathf.CeilToInt((float)Screen.height / 8);

        pathBakerCompute.Dispatch(kernel, gx, gy, 1);
    }

    private List<QuadraticBezierSpline2D> GetAsQuadratic2D(IList<GenericBezierSpline> paths)
    {
        /// Short way
        return paths.Select(p => p is QuadraticBezierSpline ? p as QuadraticBezierSpline2D : new QuadraticBezierSpline2D(p as CubicBezierSpline2D)).ToList();

        /* Long Way
        List<QuadraticBezierSpline2D> quadratic = new List<QuadraticBezierSpline2D>(paths.Count);
        for(int i = 0; i < paths.Count; i++)
        {
            if(paths[i] is QuadraticBezierSpline)
            {
                quadratic.Add(paths[i] as QuadraticBezierSpline2D);
            }
            else
            {
                QuadraticBezierSpline2D newQuadratic = new QuadraticBezierSpline2D(paths[i] as CubicBezierSpline2D);
            }
        }
        return quadratic;
        */
    }


    private void SendPathDataToGPU(IList<QuadraticBezierSpline2D> paths)
    {
        int bufferSize = paths.Sum(p => (p.vertexList.Count + p.handleList.Count) * 2);
        float[] controlPoints = new float[bufferSize];
        int usage = 0;
        for (int i = 0; i < paths.Count; i++)
        {
            float[] pathCtrlPts = paths[i].GetControlPoints();
            Array.Copy(pathCtrlPts, 0, controlPoints, usage, pathCtrlPts.Length);
            usage += pathCtrlPts.Length;
        }
        Debug.Assert(usage == bufferSize, "Error getting the control points!");
        if (controlPointsBuffer == null || controlPointsBuffer.count != bufferSize)
        {
            controlPointsBuffer?.Release(); /// In case it was not null.
            controlPointsBuffer = new ComputeBuffer(bufferSize, sizeof(float));
        }
        controlPointsBuffer.SetData(controlPoints);
    }

    public void UpdateParameters() { }

    public void ResetTexture() { }

    private void CreateTexture() { }

    //private void CreateTexture()
    //{
    //    DisplacementTexture?.Release();

    //    DisplacementTexture = new RenderTexture(Terrain.heightmapResolution, Terrain.heightmapResolution, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
    //    DisplacementTexture.enableRandomWrite = true;
    //    DisplacementTexture.filterMode = FilterMode.Bilinear;
    //    DisplacementTexture.anisoLevel = 1;
    //    DisplacementTexture.wrapMode = TextureWrapMode.Clamp;
    //    DisplacementTexture.Create();

    //    Debug.Log("Displacement Tex created: " + DisplacementTexture.format.ToString());

    //    ResetTexture();
    //}


    //public void UpdateParameters()
    //{
    //    Terrain.SendBezierToGPU(pathBakerCompute, bakePathKernel);

    //    pathBakerCompute.SetBuffer(bakePathKernel, "_CheckEndArray", checkEndBuffer);
    //    pathBakerCompute.SetTexture(bakePathKernel, "_TargetTex", DisplacementTexture);
    //    //pathBakerCompute.SetTexture(bakePathKernel, "_HeightMap", Terrain.Heightmap);
    //    pathBakerCompute.SetTexture(bakePathKernel, "_HeightMap", Terrain.TerrainMaterial.GetTexture("_HeightMap"));
    //    pathBakerCompute.SetInt("_TexResolution", Terrain.heightmapResolution);
    //    pathBakerCompute.SetVector("_TexelSize", Terrain.Heightmap.texelSize);

    //    pathBakerCompute.SetVector("_TerrainSize", Terrain.TerrainMaterial.GetVector("_TerrainSize"));
    //    pathBakerCompute.SetVector("_CarvingTransition", carvingTransition);
    //    pathBakerCompute.SetFloat("_CarvingEnabled", 1f);


    //    //"_TerrainSize"

    //    //    "_CarvingTransition"
    //    //"_Carving"
    //    //"_LateralSmoothing"
    //    //"_CarvingEnabled"
    //}

    //public void ResetTexture()
    //{
    //    pathBakerCompute.SetTexture(resetTextureKernel, "_TargetTex", DisplacementTexture);
    //    int gsz = Mathf.CeilToInt((float)Terrain.heightmapResolution / 8);
    //    pathBakerCompute.Dispatch(resetTextureKernel, gsz, gsz, 1);
    //    checkEndBuffer.GetData(checkEndArray);
    //    OnTextureUpdated?.Invoke();
    //}

    //public void BakePath()
    //{
    //    if (Terrain.PathCreator.BezierCurvePoints.Count < 4) /// Not one patch
    //    {
    //        ResetTexture();
    //        return;
    //    }

    //    System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();

    //    UpdateParameters();
    //    int gsz = Mathf.CeilToInt((float)Terrain.heightmapResolution / 8);

    //    //UnityEngine.Profiling.Profiler.BeginSample("BAKE_PATH");
    //    for (int i = 0; i < measurementIterations; i++)
    //    {
    //        pathBakerCompute.Dispatch(bakePathKernel, gsz, gsz, 1);
    //    }
    //    //UnityEngine.Profiling.Profiler.EndSample();
    //    checkEndBuffer.GetData(checkEndArray);

    //    sw.Stop();

    //    //Debug.Log("Bake time: " + sw.ElapsedMilliseconds + "ms" + " || Avg time: " + ((double)sw.ElapsedMilliseconds / measurementIterations).ToString("F6"));

    //    OnTextureUpdated?.Invoke();
    //}

    //private void OnApplicationQuit()
    //{
    //    DisplacementTexture?.Release();
    //    checkEndBuffer?.Release();
    //}
}
