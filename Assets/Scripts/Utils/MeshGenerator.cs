using UnityEngine;
using UnityEngine.Rendering;

namespace Utils
{
    public class MeshGenerator
    {
        /// <summary>
        /// Generates a regular grid.
        /// </summary>
        public static Mesh GenGridMeshWithSkirt(int resolution)
        {
            Debug.Assert(resolution >= 2, string.Format("Mesh Resolution too low ({0}). Increasing to 2.", resolution));
            resolution = Mathf.Max(resolution, 2) + 2;

            Mesh grid = new Mesh();

            // Gen vertices
            Vector3[] vertices = new Vector3[resolution * resolution];
            Vector2[] uvs = new Vector2[vertices.Length];
            Vector4[] tangents = new Vector4[vertices.Length];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector4 tangent = new Vector4(1f, 0f, 0f, -1f);
            Vector3 normal = new Vector3(0f, 1f, 0f);

            for (int i = 0, y = -1; y < (resolution - 1); y++)
            {
                for (int x = -1; x < (resolution - 1); x++, i++)
                {
                    normals[i] = normal;
                    tangents[i] = tangent;

                    // vertex x y z
                    float vX = x / (float)(resolution - 3);
                    //float vY = 0f;
                    float vZ = y / (float)(resolution - 3);

                    bool isSkirt = vX < 0 || vZ < 0 || vX > 1 || vZ > 1;

                    vX = Mathf.Clamp01(vX);
                    vZ = Mathf.Clamp01(vZ);

                    uvs[i] = new Vector2(vX, vZ);
                    vertices[i] = new Vector3(vX - 0.5f, isSkirt ? -0.5f : 0f, vZ - 0.5f); /// Origin at the center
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
            grid.indexFormat = vertices.Length >= Mathf.Pow(2, 16) ? IndexFormat.UInt32 : IndexFormat.UInt16;
#endif
            grid.name = "Grid_" + resolution;
            grid.vertices = vertices;
            grid.uv = uvs;
            grid.normals = normals;
            grid.tangents = tangents;
            grid.triangles = triangles;
            grid.UploadMeshData(false);
            //grid.RecalculateBounds();

            return grid;
        }

        public static Mesh CircleMesh(int resolution)
        {
            Debug.Assert(resolution >= 8, string.Format("Mesh Resolution too low ({0}). Increasing to 8.", resolution));
            resolution = Mathf.Max(resolution, 8);

            Mesh grid = new Mesh();

            // Gen vertices
            Vector3[] vertices = new Vector3[resolution + 1];
            //Vector2[] uvs = new Vector2[vertices.Length];
            //Vector4[] tangents = new Vector4[vertices.Length];
            Vector3[] normals = new Vector3[vertices.Length];
            //Vector4 tangent = new Vector4(1f, 0f, 0f, -1f);
            Vector3 normal = new Vector3(0f, 1f, 0f);

            vertices[0] = new Vector3(0, 0, 0);
            normals[0] = normal;

            for (int i = 0; i < resolution; i++)
            {
                float angle = i * (2 * Mathf.PI / resolution);

                normals[i + 1] = normal;
                //tangents[i + 1] = tangent;

                // vertex x y z
                float vX = Mathf.Sin(angle);
                float vY = 0f;
                float vZ = Mathf.Cos(angle);

                //vX = Mathf.Clamp01(vX);
                //vZ = Mathf.Clamp01(vZ);

                //uvs[i] = new Vector2(vX, vZ);
                vertices[i + 1] = new Vector3(vX, vY, vZ);
            }

            // Gen triangles (Clockwise)
            int[] triangles = new int[resolution * 3];
            for (int i = 1, ti = 0; i <= resolution; i++, ti += 3)
            {
                triangles[ti] = 0;
                triangles[ti + 1] = i;
                triangles[ti + 2] = (i % resolution) + 1;
            }

#if UNITY_2017_3_OR_NEWER
            grid.indexFormat = vertices.Length >= Mathf.Pow(2, 16) ? IndexFormat.UInt32 : IndexFormat.UInt16;
#endif
            grid.name = "Grid_" + resolution;
            grid.vertices = vertices;
            //grid.uv = uvs;
            grid.triangles = triangles;
            grid.normals = normals;
            //grid.tangents = tangents;
            grid.UploadMeshData(false);
            grid.RecalculateBounds();

            return grid;
        }
    }
}