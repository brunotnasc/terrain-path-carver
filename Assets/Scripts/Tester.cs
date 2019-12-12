using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class Tester : MonoBehaviour
{
    /*
    [Header("Terrain Mesh")]
    public int meshResolution = 8;

    [Header("World Position Sampler")]
    public KeyCode sampleKey = KeyCode.Mouse1;
    public GameObject marker;

    [System.NonSerialized]
    private MeshFilter meshFilter;
    [System.NonSerialized]
    private MeshRenderer meshRenderer;
    [System.NonSerialized]
    private HeightmapGenerator heightmapGenerator;
    [System.NonSerialized]
    private WorldPositionSampler posSampler;
    [System.NonSerialized]
    private PathManager roadCreator;

    public Material TerrainMaterial { get; private set; }

    private void Awake()
    {
        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.mesh = MeshGenerator.GenGridMeshWithSkirt(meshResolution);

        meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = Resources.Load<Material>("TerrainMaterial");

        TerrainMaterial = meshRenderer.sharedMaterial;
        TerrainMaterial.SetFloat("_CarvingEnabled", 1);

        heightmapGenerator = FindObjectOfType<HeightmapGenerator>();
        //heightmapGenerator.OnTextureUpdated += UpdateMaterialTexture;
        //heightmapGenerator.detailTexNoise.OnValuesUpdated += UpdateDetailParameters;

        posSampler = FindObjectOfType<WorldPositionSampler>();

        roadCreator = FindObjectOfType<PathManager>();
        //roadCreator.OnPointsListChanged += SendPointsToGPU;
        roadCreator.OnBezierUpdated += SendBezierToGPU;
    }

    private void Start()
    {
        //Vector2 p0 = Vector2.zero;
        //Vector2 p1 = new Vector2(15f, 20f);
        //Vector2 p2 = new Vector2(-8f, 4f);
        //Vector2 p3 = new Vector2(15f, 20.1f);

        //Rect r = new Rect(p0, p1);

        ////Debug.Log("p0: " + r.Contains(p0).ToString() + " | p1: " + r.Contains(p1).ToString() + " | p2: " + r.Contains(p2).ToString() + " | p3: " + r.Contains(p3).ToString());

        //MyGeometry.LineSegment2D l0 = new MyGeometry.LineSegment2D(p0, p1);
        //MyGeometry.LineSegment2D l1 = new MyGeometry.LineSegment2D(new Vector2(0f, 20f), new Vector2(15f, 0f));
        //MyGeometry.LineSegment2D l2 = new MyGeometry.LineSegment2D(new Vector2(-1f, -1f), new Vector2(16f, 21f));
        //MyGeometry.LineSegment2D l3 = new MyGeometry.LineSegment2D(new Vector2(-1f, -1f), new Vector2(-4f, -4f));

        //MyGeometry.LineSegment2D l4 = new MyGeometry.LineSegment2D(new Vector2(0f, 0f), new Vector2(15f, 0f));
        //MyGeometry.LineSegment2D l5 = new MyGeometry.LineSegment2D(new Vector2(-15f, 0f), new Vector2(2f, 0f));
        //MyGeometry.LineSegment2D l6 = new MyGeometry.LineSegment2D(new Vector2(18f, 0f), new Vector2(25f, 0f));
        //MyGeometry.LineSegment2D l7 = new MyGeometry.LineSegment2D(new Vector2(18f, 0f), new Vector2(-2f, 0f));
        //MyGeometry.LineSegment2D l8 = new MyGeometry.LineSegment2D(new Vector2(0f, 0.1f), new Vector2(15f, 0.1f));

        //Debug.Log("l4l7: " + l4.Intersects(l7).ToString());

        //Unity.Mathematics.float2 f;
        //Unity.Mathematics.float2 a = new Unity.Mathematics.float2(1, 2);
        //Unity.Mathematics.float2 b = new Unity.Mathematics.float2(3, 4);
        //f = a * b;
        //Debug.Log("MAth: " + f);

        //Debug.Log("l0l1: " + l0.Intersects(l1).ToString() + " | l1l0: " + l1.Intersects(l0).ToString() + " | l1r: " + l1.Intersects(r).ToString() + " | l2r: " + l2.Intersects(r).ToString());
        //Debug.Log("l0l3: " + l0.Intersects(l3).ToString() + " | l3r: " + l3.Intersects(r).ToString());
        //Debug.Log("l4l5: " + l4.Intersects(l5).ToString() + " | l4l6: " + l4.Intersects(l6).ToString() + " | l4l7: " + l4.Intersects(l7).ToString() + " | l6l7: " + l6.Intersects(l7).ToString() + " | l4l8: " + l4.Intersects(l8).ToString() + " isPara: " + l4.IsParallel(l8).ToString());
        //Debug.Log("l0p0: " + l0.Contains(p0) + " | l0p1: " + l0.Contains(p1) + " | l0p2: " + l0.Contains(p2) + " | l4p: " + l4.Contains(new Vector2(15.1f, 0f)));
    }

    private void Update()
    {
        if (Input.GetKeyUp(sampleKey))
        {
            posSampler.SampleCursorPosition();

            if (marker != null)
            {
                marker.transform.position = posSampler.LastSampledPosition;
            }
        }

        if (Input.GetKeyUp(KeyCode.U))
        {
            //UpdateMaterialTexture();
            //UpdateDetailParameters();
            //SendPointsToGPU();
            SendBezierToGPU();
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            TerrainMaterial.SetFloat("_CarvingEnabled", 0);
        }
        if (Input.GetKeyUp(KeyCode.Space))
        {
            TerrainMaterial.SetFloat("_CarvingEnabled", 1);
        }
    }

    //private void UpdateMaterialTexture()
    //{
    //    TerrainMaterial.SetTexture("_ParallaxMap", heightmapGenerator.HeightmapTexture);
    //    TerrainMaterial.EnableKeyword("_PARALLAX_MAP");
    //    TerrainMaterial.SetVector("_TerrainSize", transform.lossyScale);

    //    Debug.Log("Terrain Heightmap updated. _TerrainSize: " + transform.lossyScale);
    //}

    //private void UpdateDetailParameters()
    //{
    //    HeightmapGenerator.SetNoiseParameters(TerrainMaterial, heightmapGenerator.detailTexNoise);
    //    Debug.Log("Detail Noise parameters updated.");
    //}

    //private void SendPointsToGPU()
    //{
    //    //TerrainMaterial.SetBuffer("_PointsList", roadCreator.Points2DBuffer);
    //    //TerrainMaterial.SetInt("_PointsCount", roadCreator.PointsList.Count);
    //    //Debug.Log("Road points updated. (" + roadCreator.PointsList.Count + ")");
    //}

    private void SendBezierToGPU()
    {
        TerrainMaterial.SetBuffer("_BezierPoints", roadCreator.BezierPointsBuffer);
        TerrainMaterial.SetInt("_BezierPointsCount", roadCreator.BezierCurvePoints.Count);
        TerrainMaterial.SetInt("_PointsCount", roadCreator.PointsList.Count);

        Vector2 minmax = new Vector2(roadCreator.BezierCurvePoints.Min(a => a.y), roadCreator.BezierCurvePoints.Max(a => a.y));
        TerrainMaterial.SetVector("_MinMax", minmax);

        Debug.Log("Bezier points updated. (" + roadCreator.BezierCurvePoints.Count + ")");
    }

    private void OnValidate()
    {
        meshResolution = Mathf.Clamp(meshResolution, 2, 2048);

        if (Application.isPlaying && meshFilter != null)
        {
            if (meshFilter.mesh.vertexCount != (meshResolution * meshResolution))
            {
                meshFilter.mesh = MeshGenerator.GenGridMeshWithSkirt(meshResolution);
                Debug.Log("Mesh updated: " + meshResolution);
            }

            //UpdateMaterialTexture();
            //UpdateDetailParameters();
            //SendPointsToGPU();
            SendBezierToGPU();
        }
    }
    */
}
