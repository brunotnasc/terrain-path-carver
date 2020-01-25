using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

/// <summary>
/// 
/// </summary>
public static class PathBaker
{
    public class BakeArgs
    {
        public BakeParams parameters;
        public PathHash.HashData data;
        public RenderTexture heightmapTexture;
        public RenderTexture displacementTexture;
        public int pathCount;
        public int curveCount;
        public int controlPointCount;

        public static BakeArgs CompileArgs(BakeParams parameters, IEnumerable<GenericBezierSpline> toBake, ProceduralTerrain terrain)
        {
            if (parameters == null || toBake.IsNullOrEmpty() || terrain == null)
            {
                return null;
            }

            if (parameters.isQuadraticBezier)
            {
                toBake = toBake.ToQuadratic3D();
            }

            /// Prepare Hash
            Rect worldBounds = new Rect(Vector2.zero, terrain.sizeWorld.XZ());
            PathHash.HashData data;
            if (parameters.useSpatialHash)
            {
                float curveBoundsExpansion = 2f * (parameters.carvingParams.x + parameters.carvingParams.y) + 0.1f;
                data = PathHash.CreateHash(toBake.ToList(), parameters.hashDim, worldBounds, curveBoundsExpansion);
            }
            else
            {
                data = PathHash.DummyHash(toBake.ToList(), worldBounds); /// Places everything on a single cell the size of the terrain.
            }

            if (data.controlPoints.IsNullOrEmpty() || data.hashTable.IsNullOrEmpty() || data.pivotTable.IsNullOrEmpty())
            {
                return null;
            }

            return new BakeArgs
            {
                parameters = parameters,
                data = data,
                heightmapTexture = terrain.HeightmapTexture,
                displacementTexture = terrain.DisplacementTexture,
                pathCount = toBake.Count(),
                curveCount = toBake.Sum(p => p.CurveCount),
                controlPointCount = data.controlPoints.Length
            };
        }
    }

    public class BakeParams
    {
        public Vector2Int hashDim = new Vector2Int(32, 32);
        public Vector2 carvingParams = new Vector2(5f, 10f);
        public Vector2 heightBlendParams = new Vector2(0.75f, 0.985f);
        public Vector3 inclinationParams = new Vector3(0.5f, 1f, 1f);
        public Vector3 sizeWorld;
        public int iterations = 10;
        public float distanceBlendFactor = 0.1f; /// **

        public bool isQuadraticBezier = false;
        public bool useAnalyticalDistance = true;
        public bool useHeightBlending = true;
        public bool useInclination = true;
        public bool useSpatialHash = true;

        public bool useDistanceBlending = false; /// **
        public bool useAverageRoots = false; /// **
    }

    public static System.Action OnBaked { get; set; }

    private static ComputeBuffer ControlPointsBuffer;
    private static ComputeBuffer PivotTableBuffer;
    private static ComputeBuffer HashTableBuffer;
    private static ComputeShader PathBakerCompute;
    private static int ClearTextureKernel;

    public static void Initialize()
    {
        PathBakerCompute = Resources.Load<ComputeShader>("PathBaker");
        ClearTextureKernel = PathBakerCompute.FindKernel("ClearTexture");
    }

    public static void Release()
    {
        ControlPointsBuffer?.Release();
        PivotTableBuffer?.Release();
        HashTableBuffer?.Release();
    }

    public static void ClearBake(RenderTexture texture)
    {
        PathBakerCompute.SetTexture(ClearTextureKernel, "_TargetTex", texture);
        int gx = Mathf.CeilToInt(texture.width / 8f);
        int gy = Mathf.CeilToInt(texture.height / 8f);
        PathBakerCompute.Dispatch(ClearTextureKernel, gx, gy, 1);
    }

    private static int GetKernel(BakeParams p)
    {
        return
            (!p.isQuadraticBezier ? 4 : 0) |
            ((p.useAnalyticalDistance && p.isQuadraticBezier) ? 2 : 0) |
            (p.useDistanceBlending ? 1 : 0);
    }

    public static void Bake(BakeArgs args, bool clearBeforeBake = false)
    {
        if (clearBeforeBake) ClearBake(args.displacementTexture);
        SendDataToGPU(args.data);
        int kernel = GetKernel(args.parameters);
        SetBakeParameters(kernel, args.parameters, args.heightmapTexture, args.displacementTexture);
        int gx = Mathf.CeilToInt(args.displacementTexture.width / 8f);
        int gy = Mathf.CeilToInt(args.displacementTexture.height / 8f);
        UnityEngine.Profiling.Profiler.BeginSample("BAKE");
        PathBakerCompute.Dispatch(kernel, gx, gy, 1);
        UnityEngine.Profiling.Profiler.EndSample();
        OnBaked?.Invoke();
    }

    public static void Bake(BakeParams parameters, PathHash.HashData data, RenderTexture heightmap, RenderTexture displacementMap, bool clearBeforeBake = false)
    {
        Bake(new BakeArgs { parameters = parameters, data = data, heightmapTexture = heightmap, displacementTexture = displacementMap }, clearBeforeBake);
    }

    //public void BakePaths(IEnumerable<GenericBezierSpline> paths, ProceduralTerrain terrain)
    //{
    //    if (paths == null || paths.Count() == 0)
    //    {
    //        ClearTexture();
    //        return;
    //    }

    //    if (!carvingEnabled) return;

    //    List<GenericBezierSpline> quadraticPaths = GetAsQuadratic(paths);
    //    Rect worldBounds = new Rect(Vector2.zero, terrain.sizeWorld.XZ());
    //    PathHash.HashData data;
    //    if (useSpatialHash)
    //    {
    //        float curveBoundsExpansion = 2f * (carvingParams.x + carvingParams.y) + 0.1f;
    //        data = PathHash.CreateHash(quadraticPaths, hashDim, worldBounds, curveBoundsExpansion);
    //    }
    //    else
    //    {
    //        data = PathHash.DummyHash(quadraticPaths, worldBounds); /// Places everything on a single cell the size of the terrain.
    //    }
    //    SendDataToGPU(data);

    //    int kernel = (/*isCubic ? 4 : */ 0) | (useAnalyticalDistance /* && !isCubic)*/ ? 2 : 0) | (useDistanceBlending ? 1 : 0);
    //    SetBakeParameters(kernel, terrain);

    //    int gx = Mathf.CeilToInt(DisplacementTexture.width / 8f);
    //    int gy = Mathf.CeilToInt(DisplacementTexture.height / 8f);
    //    PathBakerCompute.Dispatch(kernel, gx, gy, 1);
    //    OnPathBaked?.Invoke();

    //    //Debug.Log("Bake");
    //}

    private static void SendDataToGPU(PathHash.HashData data)
    {
        /// Control Points
        if (ControlPointsBuffer == null || ControlPointsBuffer.count != data.controlPoints.Length)
        {
            ControlPointsBuffer?.Release(); /// In case it was not null.
            ControlPointsBuffer = new ComputeBuffer(data.controlPoints.Length, 4 * sizeof(float));
        }
        ControlPointsBuffer.SetData(data.controlPoints);

        /// Pivot Table
        if (PivotTableBuffer == null || PivotTableBuffer.count != data.pivotTable.Length)
        {
            PivotTableBuffer?.Release(); /// In case it was not null.
            PivotTableBuffer = new ComputeBuffer(data.pivotTable.Length, 2 * sizeof(int));
        }
        PivotTableBuffer.SetData(data.pivotTable);

        /// Hash Table
        if (HashTableBuffer == null || HashTableBuffer.count != data.hashTable.Length)
        {
            HashTableBuffer?.Release(); /// In case it was not null.
            HashTableBuffer = new ComputeBuffer(data.hashTable.Length, sizeof(int));
        }
        HashTableBuffer.SetData(data.hashTable);

        /// Hash parameters
        PathBakerCompute.SetInts("_HashDim", new int[] { data.hashDimensions.x, data.hashDimensions.y });
        PathBakerCompute.SetVector("_HashOrigin", data.hashBounds.min);
        PathBakerCompute.SetVector("_HashSize", data.hashBounds.size);
        PathBakerCompute.SetVector("_HashCellSize", data.hashBounds.size / data.hashDimensions);
    }

    private static void SetBakeParameters(int kernel, BakeParams parameters, RenderTexture heightmap, RenderTexture displacementMap)
    {
        Debug.Assert(heightmap.width == displacementMap.width && heightmap.height == displacementMap.height, "Textures have different resolutions!");

        int w = displacementMap.width;
        int h = displacementMap.height;

        /// Set shader parameters

        /// Render Textures
        PathBakerCompute.SetTexture(kernel, "_TargetTex", displacementMap);
        PathBakerCompute.SetTexture(kernel, "_HeightMap", heightmap);
        /// Buffers
        PathBakerCompute.SetBuffer(kernel, "_CtrlPts", ControlPointsBuffer);
        PathBakerCompute.SetBuffer(kernel, "_PivotTable", PivotTableBuffer);
        PathBakerCompute.SetBuffer(kernel, "_HashTable", HashTableBuffer);
        /// Parameters
        PathBakerCompute.SetVector("_TerrainSize", parameters.sizeWorld);
        PathBakerCompute.SetVector("_TargetTex_TexelSize", new Vector4(1f / w, 1f / h, w, h));
        PathBakerCompute.SetVector("_CarvingParameters",
            new Vector4(
                parameters.carvingParams.x, parameters.carvingParams.y,
                parameters.heightBlendParams.x, parameters.heightBlendParams.y));
        PathBakerCompute.SetVector("_InclinationParameters", parameters.inclinationParams);
        PathBakerCompute.SetInt("_Iterations", parameters.iterations);
        PathBakerCompute.SetFloat("_UseInclination", parameters.useInclination ? 1f : 0f);
        PathBakerCompute.SetFloat("_AvgHeight", parameters.useHeightBlending ? 1f : 0f);
        //PathBakerCompute.SetFloat("_AvgRoots", parameters.useAverageRoots ? 1f : 0f);
        //PathBakerCompute.SetFloat("_BlendFactor", parameters.distanceBlendFactor);
    }
}