using UnityEngine;
using UnityEngine.Rendering;

public class MeshGenerator
{
    /// <summary>
    /// Generates a regular grid.
    /// </summary>
    public static Mesh GenGridMesh(int resolution)
    {
        if (resolution < 2)
        {
            return null;
        }

        Mesh grid = new Mesh();

        // Gen vertices
        Vector3[] vertices = new Vector3[resolution * resolution];
        Vector2[] uvs = new Vector2[vertices.Length];
        Vector4[] tangents = new Vector4[vertices.Length];
        Vector3[] normals = new Vector3[vertices.Length];
        Vector4 tangent = new Vector4(1f, 0f, 0f, -1f);
        Vector3 normal = new Vector3(0f, 1f, 0f);

        for (int i = 0, y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++, i++)
            {
                normals[i] = normal;
                tangents[i] = tangent;

                // vertex x y z
                float vX = x / (float)(resolution - 1);
                float vY = 0f;
                float vZ = y / (float)(resolution - 1);

                vX = Mathf.Clamp01(vX);
                vZ = Mathf.Clamp01(vZ);

                uvs[i] = new Vector2(vX, vZ);
                vertices[i] = new Vector3(vX, vY, vZ);
            }
        }

        // Gen triangles (Clockwise)
        int triangleCount = 2 * (resolution * resolution - 2 * resolution + 1);
        int[] triangles = new int[triangleCount * 3];
        for (int ti = 0, vi = 0, y = 0; y < (resolution - 1); y++, vi++)
        {
            for (int x = 0; x < (resolution - 1); x++, ti += 6, vi++)
            {
                triangles[ti] = vi + 1;
                triangles[ti + 1] = triangles[ti + 4] = vi;
                triangles[ti + 2] = triangles[ti + 3] = vi + resolution + 1;
                triangles[ti + 5] = vi + resolution;
            }
        }

#if UNITY_2017_3_OR_NEWER
        grid.indexFormat = (resolution > 128) ? IndexFormat.UInt32 : IndexFormat.UInt16;
#endif
        grid.name = "Grid_" + resolution;
        grid.vertices = vertices;
        grid.uv = uvs;
        grid.triangles = triangles;
        grid.normals = normals;
        grid.tangents = tangents;
        grid.UploadMeshData(false);
        grid.RecalculateBounds();

        return grid;
    }
}
