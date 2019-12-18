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
    private ComputeShader pathBakerCompute;
    private int resetTextureKernel;

    private void Start()
    {
        pathBakerCompute = Resources.Load<ComputeShader>("PathBaker");
        resetTextureKernel = pathBakerCompute.FindKernel("ResetTexture");
    }

    public void BakePath(IList<GenericBezierSpline> paths, RenderTexture displacementTexture, RenderTexture heightmapTexture)
    {
        if (paths.Count == 0) return;

        List<QuadraticBezierSpline> quadratic2DPaths = GetAsQuadratic(paths);
        SendPathDataToGPU(quadratic2DPaths);

        int kernel = (/*isCubic ? 4 : */ 0) | (analyticalDistance /* && !isCubic)*/ ? 2 : 0) | (useBlending ? 1 : 0);
        UpdateParameters(kernel, displacementTexture, heightmapTexture, quadratic2DPaths.Sum(p => p.vertexList.Count));

        int gx = Mathf.CeilToInt(displacementTexture.width / 8f);
        int gy = Mathf.CeilToInt(displacementTexture.height / 8f);
        pathBakerCompute.Dispatch(kernel, gx, gy, 1);

        Debug.Log("Baked");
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

    private void UpdateParameters(int kernel, RenderTexture displacementTexture, RenderTexture heightmapTexture, int pathSize)
    {
        int w = displacementTexture.width;
        int h = displacementTexture.height;
        Debug.Assert(w == heightmapTexture.width && h == heightmapTexture.height, "Textures have different resolutions!");

        /// Set shader parameters
        pathBakerCompute.SetTexture(kernel, "_TargetTex", displacementTexture);
        pathBakerCompute.SetTexture(kernel, "_Heightmap", heightmapTexture);
        pathBakerCompute.SetBuffer(kernel, "_CtrlPts", controlPointsBuffer);
        pathBakerCompute.SetVector("_TargetTex_TexelSize", new Vector4(1f / w, 1f / h, w, h));
        pathBakerCompute.SetInt("_PathSize", pathSize);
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
    }
}
