using UnityEngine;

public static class HeightmapGenerator
{
    public static System.Action OnHeighmapGenerated { get; set; }

    private static ComputeShader FBmGenerator;
    private static int FillTextureKernel;

    public static void Initialize()
    {
        FBmGenerator = Resources.Load<ComputeShader>("fBmGenerator");
        FillTextureKernel = FBmGenerator.FindKernel("FillTexture");
    }

    public static void GenerateHeightmap(RenderTexture heightmap, NoiseSettings noise)
    {
        int w = heightmap.width;
        int h = heightmap.height;
        SetNoiseParameters(FBmGenerator, noise);
        FBmGenerator.SetTexture(FillTextureKernel, "_TargetTex", heightmap);
        FBmGenerator.SetVector("_TargetTex_TexelSize", new Vector4(1f / w, 1f / h, w, h));

        int gsx = Mathf.CeilToInt(w / 8f);
        int gsy = Mathf.CeilToInt(h / 8f);
        FBmGenerator.Dispatch(FillTextureKernel, gsx, gsy, 1);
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
}