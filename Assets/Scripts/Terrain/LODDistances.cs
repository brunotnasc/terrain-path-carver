using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Jun 27 2019
/// ************************************************** ///
public class LODDistances : MonoBehaviour
{
    public enum RangeType { Linear, Exponential };

    public RangeType rangeType = RangeType.Linear;
    [Range(1, 20)] public int LODCount = 1;
    [Range(0.01f, 10f)] public float factor = 0f;
    [Range(1f, 1000f)] public float baseRange;

    private Mesh circleMesh;

    private void Awake()
    {
        circleMesh = MeshGenerator.CircleMesh(128);
    }

    public float[] Radii { get; private set; }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="minDistance"></param>
    /// <param name="maxDistance"></param>
    /// <param name="LODCount">Same as the quadtree</param>
    /// <param name="factor"> -10 to 10</param>
    /// <param name="rangeType"></param>
    public void Recalculate(int LODCount, float baseRange, float factor, RangeType rangeType)
    {
        Debug.Assert(LODCount > 0, "LODCount must be grater than zero.");

        this.LODCount = LODCount;
        this.baseRange = baseRange;
        this.factor = factor;
        this.rangeType = rangeType;

        Recalculate();
    }

    /// <summary>
    /// 
    /// </summary>
    public void Recalculate()
    {
        if (Radii == null || Radii.Length < LODCount)
            Radii = new float[LODCount];

        for (int i = 0; i < LODCount; i++)
        {
            switch (rangeType)
            {
                case RangeType.Linear:
                    Radii[i] = baseRange + (baseRange * i * factor);
                    break;
                case RangeType.Exponential:
                    Radii[i] = baseRange * Mathf.Pow(factor, i);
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

        for (int i = (LODCount - 1); i >= 0; i--)
        {
            Color color = TerrainUtils.ColorCycle(i);
            color.a = 0.25f;
            Gizmos.color = color;
            Gizmos.DrawWireSphere(center, Radii[i]);
            //Gizmos.DrawWireMesh(circleMesh, 0, center, Quaternion.identity, Vector3.one * Radii[i]);
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying) Recalculate();
    }
}