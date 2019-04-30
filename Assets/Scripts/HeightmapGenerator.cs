using UnityEngine;

public class HeightmapGenerator : MonoBehaviour
{
    public int textureResolution = 128;
    public NoiseSettings noise;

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
        noise.OnValuesUpdated += UpdateTexture;

        fBmGenerator = Resources.Load<ComputeShader>("fBmGenerator");
        fillTextureKernel = fBmGenerator.FindKernel("FillTexture");

        CreateTexture();
    }

    private void Start()
    {
        UpdateTexture();
    }

    private void UpdateTexture()
    {
        SetNoiseParameters(noise);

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

    private void SetNoiseParameters(NoiseSettings parameters)
    {
        fBmGenerator.SetInt("_Seed", parameters.seed);
        fBmGenerator.SetVector("_Offset", parameters.offset);
        fBmGenerator.SetInt("_Octaves", parameters.octaves);
        fBmGenerator.SetFloat("_Lacunarity", parameters.lacunarity);
        fBmGenerator.SetFloat("_Gain", parameters.gain);
        fBmGenerator.SetFloat("_Scale", parameters.scale);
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

            UpdateTexture();
        }
    }
}
