using System.Collections.Generic;
using UnityEngine;

public class HeightmapGenerator : MonoBehaviour
{
    public NoiseSettings terrainNoise;
    [Space]
    public bool debugTexture;

    public RenderTexture HeightmapTexture { get; private set; }
    public System.Action<int> OnTextureCreated { get; set; }
    public System.Action OnHeighmapGenerated { get; set; }

    private ComputeShader fBmGenerator;
    private int fillTextureKernel;

    public void Initialize(int resolution)
    {
        fBmGenerator = Resources.Load<ComputeShader>("fBmGenerator");
        fillTextureKernel = fBmGenerator.FindKernel("FillTexture");
        CreateTexture(resolution);
        terrainNoise.OnValuesUpdated += GenerateHeightmap;
        GenerateHeightmap();
    }

    public void CreateTexture(int resolution)
    {
        if (HeightmapTexture == null || HeightmapTexture.width != resolution || HeightmapTexture.height != resolution)
        {
            if (HeightmapTexture != null) HeightmapTexture.Release();
            HeightmapTexture = TextureUtils.CreateRenderTexture(resolution, resolution, RenderTextureFormat.ARGBFloat);
            OnTextureCreated?.Invoke(resolution);
        }
        else
        {
            Debug.Log("Heightmap texture already created.");
        }
    }

    public void GenerateHeightmap()
    {
        int w = HeightmapTexture.width;
        int h = HeightmapTexture.height;
        SetNoiseParameters(fBmGenerator, terrainNoise);
        fBmGenerator.SetTexture(fillTextureKernel, "_TargetTex", HeightmapTexture);
        fBmGenerator.SetVector("_TexResolution", new Vector2(w, h));

        int gsx = Mathf.CeilToInt(w / 8f);
        int gsy = Mathf.CeilToInt(h / 8f);
        fBmGenerator.Dispatch(fillTextureKernel, gsx, gsy, 1);
        OnHeighmapGenerated?.Invoke();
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
        if (HeightmapTexture != null) HeightmapTexture.Release();
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(HeightmapGenerator))]
public class HeightmapGeneratorEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        base.OnInspectorGUI();

        if (Application.isPlaying)
        {
            if (GUILayout.Button("Generate"))
            {
                (target as HeightmapGenerator).GenerateHeightmap();
            }
        }
    }
}
#endif
