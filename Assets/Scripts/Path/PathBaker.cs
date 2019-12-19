using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PathBaker : MonoBehaviour
{
    public Vector4 carvingTransition;
    public bool useBlending = true;
    public bool analyticalDistance = true;
    public float blendFactor = 0.1f;
    public int iterations = 20;
    public bool debugTexture;

    private ComputeBuffer controlPointsBuffer;
    private ComputeBuffer hashBuffer;
    private ComputeBuffer hashTableBuffer;
    private ComputeShader pathBakerCompute;
    private int resetTextureKernel;

    public System.Action OnPathBaked { get; set; }

    private void Start()
    {
        pathBakerCompute = Resources.Load<ComputeShader>("PathBaker");
        resetTextureKernel = pathBakerCompute.FindKernel("ResetTexture");
    }

    public void BakePath(IList<GenericBezierSpline> paths, ProceduralTerrain terrain)
    {
        if (paths == null || paths.Count == 0) return;

        List<QuadraticBezierSpline> quadratic2DPaths = GetAsQuadratic(paths);
        SendPathDataToGPU(quadratic2DPaths);
        SendHashDataToGPU(paths.Sum(p => p.vertexList.Count - 1));

        int kernel = 3;// (/*isCubic ? 4 : */ 0) | (analyticalDistance /* && !isCubic)*/ ? 2 : 0) | (useBlending ? 1 : 0);
        UpdateParameters(kernel, terrain);

        int gx = Mathf.CeilToInt(terrain.DisplacementMap.width / 8f);
        int gy = Mathf.CeilToInt(terrain.DisplacementMap.height / 8f);
        pathBakerCompute.Dispatch(kernel, gx, gy, 1);
        OnPathBaked?.Invoke();
    }

    private List<QuadraticBezierSpline> GetAsQuadratic(IList<GenericBezierSpline> paths)
    {
        /// Short way
        return paths.Select(p => p is QuadraticBezierSpline ? p as QuadraticBezierSpline : new QuadraticBezierSpline3D(p as CubicBezierSpline3D)).ToList();
    }

    private void SendPathDataToGPU(IList<QuadraticBezierSpline> paths)
    {
        int bufferSize = paths.Sum(p => p.vertexList.Count + p.handleList.Count);
        List<Vector3> controlPoints = new List<Vector3>(bufferSize);
        foreach (QuadraticBezierSpline p in paths)
        {
            controlPoints.AddRange(p.GetControlPoints());
        }
        Debug.Assert(controlPoints.Count == bufferSize, "Error getting the control points!");
        if (controlPointsBuffer == null || controlPointsBuffer.count != bufferSize)
        {
            controlPointsBuffer?.Release(); /// In case it was not null.
            controlPointsBuffer = new ComputeBuffer(bufferSize, 3 * sizeof(float));
        }
        controlPointsBuffer.SetData(controlPoints);
    }

    /// <summary>
    /// THIS IS A TEMPORARY IMPLEMENTATION. REDO THIS!
    /// </summary>
    /// <param name="curveCount"></param>
    private void SendHashDataToGPU(int curveCount)
    {
        /// Hash (cells) TODO
        Vector2Int[] hash = new Vector2Int[] { new Vector2Int(0, curveCount) };

        /// Hash Table TODO
        int[] hashTable = new int[curveCount];
        for (int i = 0; i < hashTable.Length; i++) { hashTable[i] = i; }

        /// Send Hash (cells)
        if (hashBuffer == null || hashBuffer.count != hash.Length)
        {
            hashBuffer?.Release(); /// In case it was not null.
            hashBuffer = new ComputeBuffer(hash.Length, 2 * sizeof(int));
        }
        hashBuffer.SetData(hash);

        /// Send Hash Table
        if (hashTableBuffer == null || hashTableBuffer.count != hashTable.Length)
        {
            hashTableBuffer?.Release(); /// In case it was not null.
            hashTableBuffer = new ComputeBuffer(hashTable.Length, sizeof(int));
        }
        hashTableBuffer.SetData(hashTable);
    }

    private void UpdateParameters(int kernel, ProceduralTerrain terrain)
    {
        int w = terrain.DisplacementMap.width;
        int h = terrain.DisplacementMap.height;
        Debug.Assert(w == terrain.Heightmap.width && h == terrain.Heightmap.height, "Textures have different resolutions!");

        /// Set shader parameters
        pathBakerCompute.SetTexture(kernel, "_TargetTex", terrain.DisplacementMap);
        pathBakerCompute.SetTexture(kernel, "_HeightMap", terrain.Heightmap);
        pathBakerCompute.SetBuffer(kernel, "_CtrlPts", controlPointsBuffer);
        pathBakerCompute.SetBuffer(kernel, "_Hash", hashBuffer);
        pathBakerCompute.SetBuffer(kernel, "_HashTable", hashTableBuffer);
        pathBakerCompute.SetVector("_TerrainSize", terrain.sizeWorld);
        pathBakerCompute.SetVector("_TargetTex_TexelSize", new Vector4(1f / w, 1f / h, w, h));
        pathBakerCompute.SetVector("_CarvingTransition", carvingTransition);
        pathBakerCompute.SetInt("_HashDim", 1); ///  TODO
        pathBakerCompute.SetInt("_Iterations", iterations);
        pathBakerCompute.SetFloat("_PolyBlendFactor", blendFactor);
    }

    public void ResetTexture(RenderTexture displacementTexture)
    {
        pathBakerCompute.SetTexture(resetTextureKernel, "_TargetTex", displacementTexture);
        int gx = Mathf.CeilToInt(displacementTexture.width / 8f);
        int gy = Mathf.CeilToInt(displacementTexture.height / 8f);
        pathBakerCompute.Dispatch(resetTextureKernel, gx, gy, 1);
    }

    private void OnApplicationQuit()
    {
        controlPointsBuffer?.Release();
        hashBuffer?.Release();
        hashTableBuffer?.Release();
    }
}
