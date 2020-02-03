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
    [System.Flags]
    public enum BakeMode
    {
        Default = 0,
        UseInclination = 1,
        BlendHeight = 2,
        BlendDistance = 4,
        Analytical = 8,
        Cubic = 16
    }

    public class BakeArgs
    {
        public BakeMode mode;
        public BakeParams parameters;
        public PathHash.HashData data;
        public RenderTexture heightmapTexture;
        public RenderTexture displacementTexture;

        private BakeArgs() { }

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

            BakeMode mode = BakeMode.Default;
            mode |= parameters.isQuadraticBezier ? BakeMode.Default : BakeMode.Cubic;
            mode |= parameters.useAnalyticalDistance && parameters.isQuadraticBezier ? BakeMode.Analytical : BakeMode.Default;
            mode |= parameters.useDistanceBlending ? BakeMode.BlendDistance : BakeMode.Default;
            mode |= parameters.useHeightBlending ? BakeMode.BlendHeight : BakeMode.Default;
            mode |= parameters.useInclination ? BakeMode.UseInclination : BakeMode.Default;

            return new BakeArgs
            {
                mode = mode,
                parameters = parameters,
                data = data,
                heightmapTexture = terrain.HeightmapTexture,
                displacementTexture = terrain.DisplacementTexture,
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
        public float distanceBlendFactor = 0.1f;
        public bool isQuadraticBezier = false;
        public bool useAnalyticalDistance = true;
        public bool useHeightBlending = true;
        public bool useInclination = true;
        public bool useSpatialHash = true;
        public bool useDistanceBlending = false;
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

    public static void Bake(BakeArgs args, bool clearBeforeBake = false)
    {
        if (clearBeforeBake) ClearBake(args.displacementTexture);

        PrepareForDispatch(args, out int kernel, out int x, out int y);
        Dispatch(kernel, x, y);
        OnBaked?.Invoke();
    }

    public static void PrepareForDispatch(BakeArgs args, out int kernel, out int threadGroupsX, out int threadGroupsY)
    {
        SendDataToGPU(args.data);
        kernel = (int)args.mode;
        SetBakeParameters(kernel, args.parameters, args.heightmapTexture, args.displacementTexture);
        PathBakerCompute.GetKernelThreadGroupSizes(kernel, out uint threadGroupSizeX, out uint threadGroupSizeY, out _);
        threadGroupsX = Mathf.CeilToInt(args.displacementTexture.width / threadGroupSizeX);
        threadGroupsY = Mathf.CeilToInt(args.displacementTexture.height / threadGroupSizeY);
    }

    public static void Dispatch(int kernel, int threadGroupsX, int threadGroupsY)
    {
        PathBakerCompute.Dispatch(kernel, threadGroupsX, threadGroupsY, 1);
    }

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
        PathBakerCompute.SetFloat("_BlendDistanceFactor", parameters.distanceBlendFactor);
        PathBakerCompute.SetInt("_Iterations", parameters.iterations);
    }
}