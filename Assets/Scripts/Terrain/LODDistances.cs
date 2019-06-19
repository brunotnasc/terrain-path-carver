using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Oct 1st 2018
/// ************************************************** ///
public class LODDistances : MonoBehaviour
{
    public enum RangeType { Linear, Parabolic };

    public RangeType rangeType = RangeType.Linear;
    [Range(1, 20)] public int LODLevels = 1;
    [Range(-10f, 10f)] public float factor = 0f;
    [Range(1f, 10000f)] public float minDistance;
    [Range(1f, 10000f)] public float maxDistance;

    public float[] Radii { get; private set; }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="minDistance"></param>
    /// <param name="maxDistance"></param>
    /// <param name="LODLevels">Same as the quadtree</param>
    /// <param name="factor"> -10 to 10</param>
    /// <param name="rangeType"></param>
    public void Recalculate(float minDistance, float maxDistance, int LODLevels, RangeType rangeType = RangeType.Linear, float factor = 0f)
    {
        this.minDistance = minDistance;
        this.maxDistance = maxDistance;
        this.LODLevels = LODLevels;
        this.factor = factor;
        this.rangeType = rangeType;

        Recalculate();
    }

    /// <summary>
    /// 
    /// </summary>
    public void Recalculate()
    {
        maxDistance = Mathf.Max(maxDistance, LODLevels - 1 + minDistance);
        factor = Mathf.Min(factor, Mathf.Log10(maxDistance) * 0.9f);

        float a = ((maxDistance - minDistance) / (LODLevels - 1f));
        float c = (1f / a) * Mathf.Pow(10f, factor);
        float t = Mathf.Log((LODLevels - 1) / c) / Mathf.Log(maxDistance - minDistance);

        //Debug.Assert(a >= 1f, "Distance range too short! Radii might be wrong.");

        if (Radii == null || Radii.Length < LODLevels)
            Radii = new float[LODLevels];

        for (int x = 0; x < LODLevels; x++)
        {
            int i = LODLevels - 1 - x;

            switch (rangeType)
            {
                case RangeType.Linear: /// Linear
                    Radii[i] = a * factor * x + minDistance;
                    break;
                case RangeType.Parabolic: /// Parabolic
                    Radii[i] = Mathf.Pow(x / c, 1f / t) + minDistance;
                    break;
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="center"></param>
    public void DebugWithGizmos(Vector3 center)
    {
        if (Radii == null) return;

        for (int i = 0; i < LODLevels; i++)
        {
            Gizmos.color = TerrainUtils.ColorCycle(i);
            Gizmos.DrawWireSphere(center, Radii[i]);
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying) Recalculate();
    }
}