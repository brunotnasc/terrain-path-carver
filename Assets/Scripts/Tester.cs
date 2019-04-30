using UnityEngine;

public class Tester : MonoBehaviour
{
    public int meshResolution = 8;

    [System.NonSerialized]
    private MeshFilter meshFilter;

    private void Awake()
    {
        meshFilter = gameObject.AddComponent<MeshFilter>();
        meshFilter.mesh = MeshGenerator.GenGridMesh(meshResolution);

        MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.material = new Material(Shader.Find("Standard"));
    }

    private void OnValidate()
    {
        if (Application.isPlaying && meshFilter != null)
        {
            if (meshFilter.mesh.vertexCount != (meshResolution * meshResolution))
            {
                meshFilter.mesh = MeshGenerator.GenGridMesh(meshResolution);
            }
        }
    }
}
