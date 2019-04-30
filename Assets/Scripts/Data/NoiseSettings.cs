using UnityEngine;

/// <summary>
/// Parâmetros para geração do HeightMap a partir de um mapa de ruído
/// </summary>
[CreateAssetMenu()]
public class NoiseSettings : UpdatableData
{
    public int seed;
    public Vector2 offset;
    public int octaves;
    public float lacunarity;
    public float gain;
    public float scale;

#if UNITY_EDITOR

    protected override void OnValidate()
    {
        base.OnValidate();
    }

#endif
}
