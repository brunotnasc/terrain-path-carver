using UnityEngine;

public class HeightmapGenerator : MonoBehaviour
{
    public int texRes = 128;

    public Texture2D heightmapTex;

    public ComputeShader fBmGenerator = Resources.Load<ComputeShader>("fBmGenerator");

    private void Awake()
    {
        CreateTexture();
    }

    private void CreateTexture()
    {
        heightmapTex = new Texture2D(texRes, texRes, TextureFormat.RFloat, false, true);
        heightmapTex.filterMode = FilterMode.Bilinear;
        heightmapTex.anisoLevel = 1;
        heightmapTex.wrapMode = TextureWrapMode.Clamp;
    }

    private void OnValidate()
    {
        if (Application.isPlaying && heightmapTex != null)
        {
            if (heightmapTex.width != texRes)
            {
                CreateTexture();
            }
        }
    }
}
