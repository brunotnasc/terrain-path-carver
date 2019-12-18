using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//namespace Utils
//{
public static class MathUtils
{
    public static float Smootherstep(float a, float b, float v)
    {
        float x = Mathf.Clamp01((v - a) / (b - a));
        return x * x * x * (x * (x * 6f - 15f) + 10f);
    }

    public static float Smoothstep(float a, float b, float v)
    {
        float x = Mathf.Clamp01((v - a) / (b - a));
        return x * x * (3f - 2f * x);
    }

    public static float Cross2D(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }
}

public static class TextureUtils
{
    public static RenderTexture CreateRenderTexture(int width, int height, RenderTextureFormat format,
        RenderTextureReadWrite colorMode = RenderTextureReadWrite.Linear,
        FilterMode filterMode = FilterMode.Bilinear,
        TextureWrapMode wrapMode = TextureWrapMode.Clamp,
        int anisioLevel = 1,
        bool randomWrite = true)
    {
        RenderTexture tex = new RenderTexture(width, height, 0, format, colorMode)
        {
            enableRandomWrite = randomWrite,
            filterMode = filterMode,
            anisoLevel = anisioLevel,
            wrapMode = wrapMode
        };
        tex.Create();
        return tex;
    }
}

//public static class VectorUtils
//{
//    public static float[] ToFloat2(this Vector2 vec)
//    {
//        return new float[] { vec.x, vec.y };
//    }

//    public static float[] ToFloat2(this Vector3 vec)
//    {
//        return new float[] { vec.x, vec.y };
//    }

//    public static float[] ToFloat3(this Vector2 vec)
//    {
//        return new float[] { vec.x, vec.y, 0f };
//    }

//    public static float[] ToFloat3(this Vector3 vec)
//    {
//        return new float[] { vec.x, vec.y, vec.z };
//    }
//}
//}