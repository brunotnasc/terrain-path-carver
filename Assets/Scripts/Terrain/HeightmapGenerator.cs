using UnityEngine;
using System.Collections.Generic;

public class HeightmapGenerator : MonoBehaviour
{
    public int textureResolution = 128;
    public NoiseSettings terrainNoise;
    //public NoiseSettings detailTexNoise;

    public RenderTexture HeightmapTexture { get; private set; }

    private ComputeShader fBmGenerator;
    //private ComputeShader imageFilters;
    //private ComputeShader eroder;
    private int fillTextureKernel;

    //private int unsharpMaskingKernel;
    //private int sharpenKernel;
    //private int contrastKernel;
    //private int erodeTerrainKernel;

    //public int erosionIterations = 10000;
    //public int erosionDropSteps = 30;

    [Space]
    //[Range(-5, 5)]
    //public float contrast;

    [Space]
    public bool debugTexture;

    public System.Action<IList<GenericBezierSpline>> OnTextureUpdated { get; set; }

    public void Initialize(int resolution)
    {
        terrainNoise.OnValuesUpdated += UpdateHeightmapTexture;

        fBmGenerator = Resources.Load<ComputeShader>("fBmGenerator");
        fillTextureKernel = fBmGenerator.FindKernel("FillTexture");

        //imageFilters = Resources.Load<ComputeShader>("ImageFilters");
        //unsharpMaskingKernel = imageFilters.FindKernel("UnsharpMasking");
        //sharpenKernel = imageFilters.FindKernel("Sharpen");
        //contrastKernel = imageFilters.FindKernel("Contrast");

        //eroder = Resources.Load<ComputeShader>("TerrainErosion");
        //erodeTerrainKernel = eroder.FindKernel("ErodeTerrain");

        textureResolution = resolution;
        CreateTexture();
    }

    private void Start()
    {
        //UpdateHeightmapTexture();
    }

    private void CreateTexture()
    {
        HeightmapTexture?.Release();

        HeightmapTexture = new RenderTexture(textureResolution, textureResolution, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        HeightmapTexture.enableRandomWrite = true;
        HeightmapTexture.filterMode = FilterMode.Bilinear;
        HeightmapTexture.anisoLevel = 1;
        HeightmapTexture.wrapMode = TextureWrapMode.Clamp;
        HeightmapTexture.Create();

        //imageFilters.SetTexture(unsharpMaskingKernel, "_TargetTex", HeightmapTexture);
        //imageFilters.SetTexture(sharpenKernel, "_TargetTex", HeightmapTexture);
        //imageFilters.SetTexture(contrastKernel, "_TargetTex", HeightmapTexture);
        //imageFilters.SetInt("_TexResolution", textureResolution);

        //eroder.SetTexture(erodeTerrainKernel, "_TargetTex", HeightmapTexture);
        //eroder.SetInt("_TexResolution", textureResolution);

        Debug.Log("Heightmap texture created: " + textureResolution);
    }

    public void UpdateHeightmapTexture(int resolution)
    {
        if (HeightmapTexture.width != resolution)
        {
            textureResolution = resolution;
            CreateTexture();
        }

        UpdateHeightmapTexture();
    }

    public void UpdateHeightmapTexture()
    {
        SetNoiseParameters(fBmGenerator, terrainNoise);
        fBmGenerator.SetTexture(fillTextureKernel, "_TargetTex", HeightmapTexture);
        fBmGenerator.SetInt("_TexResolution", textureResolution);
        int gsz = Mathf.CeilToInt(textureResolution / 8f);
        fBmGenerator.Dispatch(fillTextureKernel, gsz, gsz, 1);

        Debug.Log("Heightmap texture updated.");

        OnTextureUpdated?.Invoke();
    }

    //public void UnsharpMaskingFilter()
    //{
    //    int gsz = Mathf.CeilToInt(textureResolution / 8f);
    //    imageFilters.Dispatch(unsharpMaskingKernel, gsz, gsz, 1);

    //    Debug.Log("Unsharp Masking filter applied.");

    //    OnTextureUpdated?.Invoke();
    //}

    //public void SharpenFilter()
    //{
    //    int gsz = Mathf.CeilToInt(textureResolution / 8f);
    //    imageFilters.Dispatch(sharpenKernel, gsz, gsz, 1);

    //    Debug.Log("Sharpen filter applied.");

    //    OnTextureUpdated?.Invoke();
    //}

    //public void ContrastFilter()
    //{
    //    imageFilters.SetFloat("_ContrastValue", contrast);

    //    int gsz = Mathf.CeilToInt(textureResolution / 8f);
    //    imageFilters.Dispatch(contrastKernel, gsz, gsz, 1);

    //    Debug.Log("Sharpen filter applied.");

    //    OnTextureUpdated?.Invoke();
    //}

    //public void ErodeHeightmap()
    //{
    //    eroder.SetInt("_Iterations", erosionIterations);
    //    eroder.SetInt("_DropSteps", erosionDropSteps);

    //    int gsz = Mathf.CeilToInt(textureResolution / 8f);
    //    eroder.Dispatch(erodeTerrainKernel, gsz, gsz, 1);

    //    //Debug.Log("Heightmap texture sharpened.");

    //    OnTextureUpdated?.Invoke();
    //}

    public static void SetNoiseParameters(ComputeShader compute, NoiseSettings parameters)
    {
        compute.SetInt("_Seed", parameters.seed);
        compute.SetVector("_Offset", parameters.offset);
        compute.SetInt("_Octaves", parameters.octaves);
        compute.SetFloat("_Lacunarity", parameters.lacunarity);
        compute.SetFloat("_Gain", parameters.gain);
        compute.SetFloat("_Scale", parameters.scale);
    }

    public static void SetNoiseParameters(Material material, NoiseSettings parameters)
    {
        material.SetInt("_Seed", parameters.seed);
        material.SetVector("_Offset", parameters.offset);
        material.SetInt("_Octaves", parameters.octaves);
        material.SetFloat("_Lacunarity", parameters.lacunarity);
        material.SetFloat("_Gain", parameters.gain);
        material.SetFloat("_Scale", parameters.scale);
    }

    private void OnApplicationQuit()
    {
        HeightmapTexture?.Release();
    }

    private void OnValidate()
    {
        textureResolution = Mathf.Clamp(textureResolution, 1, 4096);

        if (Application.isPlaying && HeightmapTexture != null)
        {
            UpdateHeightmapTexture(textureResolution);
        }
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(HeightmapGenerator))]
public class HeightmapGeneratorEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if (!Application.isPlaying) return;

        GUILayout.Space(10f);

        if (GUILayout.Button("Regenerate"))
        {
            (target as HeightmapGenerator).UpdateHeightmapTexture();
        }

        //GUILayout.Space(5f);

        //if (GUILayout.Button("Unsharp Masking"))
        //{
        //    (target as HeightmapGenerator).SharpenFilter();
        //}

        //if (GUILayout.Button("Sharpen"))
        //{
        //    (target as HeightmapGenerator).UnsharpMaskingFilter();
        //}

        //if (GUILayout.Button("Contrast"))
        //{
        //    (target as HeightmapGenerator).ContrastFilter();
        //}

        GUILayout.Space(5f);

        //if (GUILayout.Button("Erode"))
        //{
        //    (target as HeightmapGenerator).ErodeHeightmap();
        //}
    }
}
#endif
