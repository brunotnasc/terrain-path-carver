using UnityEngine;

public class HeightmapGenerator : MonoBehaviour
{
    public int textureResolution = 128;
    public NoiseSettings terrainNoise;
    public NoiseSettings detailTexNoise;

    public RenderTexture HeightmapTexture { get { return heightmapTex; } }

    [System.NonSerialized]
    private RenderTexture heightmapTex;
    [System.NonSerialized]
    private ComputeShader fBmGenerator;
    [System.NonSerialized]
    private int fillTextureKernel;

    public UnityEngine.Events.UnityAction OnTextureUpdated { get; set; }

    private void Awake()
    {
        terrainNoise.OnValuesUpdated += UpdateHeightmapTexture;

        fBmGenerator = Resources.Load<ComputeShader>("fBmGenerator");
        fillTextureKernel = fBmGenerator.FindKernel("FillTexture");

        CreateTexture();
    }

    private void Start()
    {
        UpdateHeightmapTexture();
    }

    private void UpdateHeightmapTexture()
    {
        SetNoiseParameters(fBmGenerator, terrainNoise);

        int gsz = Mathf.CeilToInt(textureResolution / 8f);
        fBmGenerator.Dispatch(fillTextureKernel, gsz, gsz, 1);

        Debug.Log("Heightmap texture updated.");

        OnTextureUpdated?.Invoke();
    }

    private void CreateTexture()
    {
        heightmapTex?.Release();

        heightmapTex = new RenderTexture(textureResolution, textureResolution, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
        heightmapTex.enableRandomWrite = true;
        heightmapTex.filterMode = FilterMode.Bilinear;
        heightmapTex.anisoLevel = 1;
        heightmapTex.wrapMode = TextureWrapMode.Clamp;
        heightmapTex.Create();

        fBmGenerator.SetTexture(fillTextureKernel, "_TargetTex", heightmapTex);
        fBmGenerator.SetInt("_TexResolution", textureResolution);

        Debug.Log("Heightmap texture created: " + textureResolution);
    }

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
        heightmapTex?.Release();
    }

    private void OnValidate()
    {
        textureResolution = Mathf.Clamp(textureResolution, 1, 4096);

        if (Application.isPlaying && heightmapTex != null)
        {
            if (heightmapTex.width != textureResolution)
            {
                CreateTexture();
            }

            UpdateHeightmapTexture();
        }
    }
}
