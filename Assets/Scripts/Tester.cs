using UnityEngine;

public class Tester : MonoBehaviour
{
    public int meshResolution = 8;

    [System.NonSerialized]
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    [System.NonSerialized]
    private HeightmapGenerator heightmapGenerator;

    private void Awake()
    {
        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.mesh = MeshGenerator.GenGridMesh(meshResolution);

        meshRenderer = gameObject.AddComponent<MeshRenderer>();
        meshRenderer.material = Resources.Load<Material>("TerrainMaterial");//new Material(Shader.Find("My Custom/My Lighting"));

        heightmapGenerator = FindObjectOfType<HeightmapGenerator>();
        heightmapGenerator.OnTextureUpdated += UpdateMaterialTexture;
    }

    private void UpdateMaterialTexture()
    {
        meshRenderer.material.mainTexture = heightmapGenerator.HeightmapTexture;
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
