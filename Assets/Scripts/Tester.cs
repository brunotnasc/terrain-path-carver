using UnityEngine;

public class Tester : MonoBehaviour
{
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
    private WorldSpacePositionSampler posSampler;

    private void Awake()
    {
        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.mesh = MeshGenerator.GenGridMesh(meshResolution);

        meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = Resources.Load<Material>("TerrainMaterial");//new Material(Shader.Find("My Custom/My Lighting"));

        heightmapGenerator = FindObjectOfType<HeightmapGenerator>();
        heightmapGenerator.OnTextureUpdated += UpdateMaterialTexture;

        posSampler = FindObjectOfType<WorldSpacePositionSampler>();
    }

    private void Update()
    {
        if (Input.GetKeyUp(sampleKey))
        {
            posSampler.SampleCursorPosition();

            if (marker != null)
            {
                marker.transform.position = posSampler.LastWorldPosition;
            }
        }
    }

    private void UpdateMaterialTexture()
    {
        meshRenderer.sharedMaterial.mainTexture = heightmapGenerator.HeightmapTexture;
    }

    private void OnValidate()
    {
        meshResolution = Mathf.Clamp(meshResolution, 2, 2048);

        if (Application.isPlaying && meshFilter != null)
        {
            if (meshFilter.mesh.vertexCount != (meshResolution * meshResolution))
            {
                meshFilter.mesh = MeshGenerator.GenGridMesh(meshResolution);
                Debug.Log("Mesh updated: " + meshResolution);
            }
        }
    }
}
