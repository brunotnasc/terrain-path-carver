using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PathBaker : MonoBehaviour
{
    public Vector4 carvingTransition;
    //public int measurementIterations = 1;

    //public ProceduralTerrain Terrain { get; private set; }

    //public RenderTexture DisplacementTexture { get; private set; }

    private ComputeShader pathBakerCompute;
    private int bakePathKernel;
    private int resetTextureKernel;
    //private ComputeBuffer checkEndBuffer;
    //private float[] checkEndArray;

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
        bakePathKernel = pathBakerCompute.FindKernel("BakePath");
        resetTextureKernel = pathBakerCompute.FindKernel("ResetTexture");
        //checkEndBuffer = new ComputeBuffer(1, sizeof(float));
        //checkEndArray = new float[1] { -1 };
        //checkEndBuffer.SetData(checkEndArray);
        //carvingTransition = Terrain.TerrainMaterial.GetVector("_CarvingTransition");
        //CreateTexture();
    }

    public void BakePath() { }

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
