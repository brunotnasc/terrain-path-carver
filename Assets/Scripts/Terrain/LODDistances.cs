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

    public bool IsInitialized { get; private set; }

    private Mesh circleMesh;

    private void Awake()
    {
        circleMesh = Utils.MeshGenerator.CircleMesh(128);
    }

    public float[] Distances { get; private set; }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="LODCount"></param>
    /// <param name="baseRange"></param>
    /// <param name="factor"></param>
    /// <param name="rangeType"></param>
    public void Initialize(int LODCount, float baseRange, float factor, RangeType rangeType)
    {
        Debug.Assert(LODCount > 0, "LODCount must be grater than zero.");
        Debug.Assert(baseRange > 0, "LODCount must be grater than zero.");
        Debug.Assert(factor > 0, "LODCount must be grater than zero.");

        this.LODCount = LODCount - 1;
        this.baseRange = baseRange;
        this.factor = factor;
        this.rangeType = rangeType;

        CalculateDistances();
    }

    /// <summary>
    /// 
    /// </summary>
    public void CalculateDistances()
    {
        if (Distances == null || Distances.Length != LODCount)
            Distances = new float[LODCount];

        for (int i = 0; i < LODCount; i++)
        {
            switch (rangeType)
            {
                case RangeType.Linear:
                    Distances[i] = baseRange + (baseRange * i * factor);
                    break;
                case RangeType.Exponential:
                    Distances[i] = baseRange * Mathf.Pow(factor, i);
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
        if (Distances == null) return;

        for (int i = (LODCount - 1); i >= 0; i--)
        {
            Color color = TerrainUtils.ColorCycle(i);
            color.a = 0.25f;
            Gizmos.color = color;
            Gizmos.DrawWireSphere(center, Distances[i]);
            //Gizmos.DrawWireMesh(circleMesh, 0, center, Quaternion.identity, Vector3.one * Radii[i]);
        }
    }

    //private void OnValidate()
    //{
    //    if (Application.isPlaying) CalculateDistances();
    //}
}