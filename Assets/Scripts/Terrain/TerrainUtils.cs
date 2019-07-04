using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Runtime.CompilerServices;

/// ************************************************** ///
/// Autor: Bruno Torres do Nascimento
/// bruno.t.nasc@gmail.com | brunotn@inf.ufsm.br
/// 
/// Last update: Sep 17 2018
/// ************************************************** ///

public static class TerrainUtils
{
    /// <summary>
    /// Generates a flat 2D grid mesh.
    /// </summary>
    /// <param name="size">Size of the grid. Vertices per dimension will be (size + 1).</param>
    /// <param name="addSkirts">Adds 2 vertices to each grid dimension</param>
    /// <returns></returns>
    public static Mesh GenerateGrid2D(int size, bool addSkirts = false)
    {
        //System.Diagnostics.Stopwatch sw = new System.Diagnostics.Stopwatch();
        //sw.Start();

        if (size < 1)
        {
            Debug.LogError("Cannot generate grid! Size must be greater than 0.");
            return null;
        }

        Mesh grid = new Mesh();
        int gridSize = size + (addSkirts ? 3 : 1);
        int vertexCount = gridSize * gridSize;
        float oneEight = size / 8f; /// skirt size is 1/8 the size of the grid
        Vector3[] vertices = new Vector3[vertexCount];
        Vector2[] uv = new Vector2[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        Vector4[] tangents = new Vector4[vertexCount];
        Vector3 normal = new Vector3(0, 1, 0);
        Vector4 tangent = new Vector4(1, 0, 0, -1); /// w = -1 to invert the binormal (normal X tangent) https://docs.unity3d.com/2018.3/Documentation/ScriptReference/Mesh-tangents.html

        for (int i = 0, y = 0; y < gridSize; y++)
        {
            for (int x = 0; x < gridSize; x++, i++)
            {
                /// Offsets used for grids with skirts
                bool bottom = y == 0;
                bool top = y == (gridSize - 1);
                bool left = x == 0;
                bool right = x == (gridSize - 1);
                bool isSkirtBorder = addSkirts && (bottom || top || left || right);
                Vector2 vertIndexOffset = !addSkirts ? Vector2.zero : (!isSkirtBorder ? Vector2.one : new Vector2(left ? 0 : (right ? 2f : 1f), bottom ? 0f : (top ? 2f : 1f)));
                Vector2 uvIndexOffset = !addSkirts ? Vector2.zero : (!isSkirtBorder ? Vector2.one : new Vector2((left || right) ? oneEight : 1f, (bottom || top) ? oneEight : 1f));

                /// Vertices
                vertices[i] = new Vector3(
                    ((x - vertIndexOffset.x) / size) - 0.5f,
                    isSkirtBorder ? -0.125f : 0f,
                    ((y - vertIndexOffset.y) / size) - 0.5f);

                //if (scaleWithSize) vertices[i] *= size;

                /// Normals
                normals[i] = normal; /// Flat grid; all normals point up

                /// UVs
                uv[i] = isSkirtBorder ? -Vector2.one : new Vector2(
                   (x - uvIndexOffset.x) / size,
                   (y - uvIndexOffset.y) / size);

                /// Tangents
                tangents[i] = tangent;

                /// Debug
                //Debug.Log("x,y: " + (x - indexOffset.x) + " " + (y - indexOffset.y) + " | V: " + vertices[i] + " | N: " + normals[i] + " | UV: " + uv[i]);
            }
        }

        /// Triangles
        int[] triangles = new int[(gridSize - 1) * (gridSize - 1) * 6];
        for (int ti = 0, vi = 0, y = 0; y < (gridSize - 1); y++)
        {
            for (int x = 0; x < (gridSize - 1); x++, ti += 6)
            {
                vi = y * gridSize + x; /// Base vertex index

                /// Two triangles per iteration; (0, 1, 2) and (3, 4, 5)
                /// Index scheme (clockwise):
                /// (1|4)---( 5 )
                ///   |   \   |
                /// ( 0 )---(2|3)
                triangles[ti] = vi;
                triangles[ti + 1] = triangles[ti + 4] = vi + gridSize;
                triangles[ti + 2] = triangles[ti + 3] = vi + 1;
                triangles[ti + 5] = vi + gridSize + 1;

                /// Debug
                //Debug.Log("(" + triangles[ti] + ", " + triangles[ti+1] + ", " + triangles[ti+2] + ") | (" + triangles[ti+3] + ", " + triangles[ti+4] + ", " + triangles[ti+5] + ")");
            }
        }

#if UNITY_2017_3_OR_NEWER
        /// https://docs.unity3d.com/2018.3/Documentation/ScriptReference/Mesh-indexFormat.html
        if (gridSize > 255)
            grid.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        else
            grid.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
#endif
        grid.name = "Grid" + (addSkirts ? "WithSkirts" : "") + size;
        grid.vertices = vertices;
        grid.uv = uv;
        grid.normals = normals;
        /// Assing the tangent after assigning the normals. https://docs.unity3d.com/ScriptReference/Mesh-tangents.html
        grid.tangents = tangents;
        grid.triangles = triangles;
        /// Assigning triangles automatically recalculates the bounding volume. https://docs.unity3d.com/2018.3/Documentation/ScriptReference/Mesh.RecalculateBounds.html
        grid.UploadMeshData(false); /// setting markNoLongerReadable false keeps the mesh in the main memory after it's sent to the GPU (not sure if needed)

        //sw.Stop();
        //Debug.Log("Grid generated in: " + sw.ElapsedMilliseconds + " ms");

        return grid;
    }

    public static Mesh CopyMesh(Mesh baseMesh)
    {
        Mesh newMesh = new Mesh();
        newMesh.indexFormat = baseMesh.indexFormat;
        newMesh.name = baseMesh.name + "_copy";

        //Vector3[] verts = baseMesh.vertices;
        //for(int i = 1; i < 130; i++)
        //{
        //    for (int j = 1; j < 130; j++)
        //    {
        //        if (!(i == 1 || i == 129 || j == 1 || j == 129)) continue;

        //        int k = i * 131 + j;

        //        Debug.Log(i + " | " + j + " | " + k);

        //        verts[k].y -= .05f;
        //    }
        //}
        //newMesh.vertices = verts;


        newMesh.vertices = baseMesh.vertices;// verts;
        newMesh.uv = baseMesh.uv;
        newMesh.normals = baseMesh.normals;
        newMesh.tangents = baseMesh.tangents;
        newMesh.triangles = baseMesh.triangles;
        newMesh.UploadMeshData(false);
        return newMesh;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="AABBbox"></param>
    /// <param name="sphere"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool BoxIntersectsSphere(Bounds AABBbox, BoundingSphere sphere)
    {
        return (GetClosestPointOnAABB(AABBbox, sphere.position) - sphere.position).magnitude <= sphere.radius;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="AABBbox"></param>
    /// <param name="sphere"></param>
    /// <returns></returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector3 GetClosestPointOnAABB(Bounds bounds, Vector3 point)
    {
        float x1 = bounds.min.x > point.x ? bounds.min.x : point.x;
        float y1 = bounds.min.y > point.y ? bounds.min.y : point.y;
        float z1 = bounds.min.z > point.z ? bounds.min.z : point.z;

        return new Vector3(
            x1 < bounds.max.x ? x1 : bounds.max.x,
            y1 < bounds.max.y ? y1 : bounds.max.y,
            z1 < bounds.max.z ? z1 : bounds.max.z
            );
    }

    ///// https://gdbooks.gitbooks.io/3dcollisions/content/Chapter2/static_aabb_plane.html
    /// ERRO ************************
    public static bool TestPlanesAABB(Plane[] planes, Bounds bounds)
    {
        bool intersect = false;

        for (int i = 0; i < 6 && !intersect; i++)
        {
            //// Convert AABB to center-extents representation
            Vector3 c = bounds.center;
            Vector3 e = bounds.extents;

            // Compute the projection interval radius of b onto L(t) = b.c + t * p.n
            float r =
                  e.x * Mathf.Abs(planes[i].normal.x)
                + e.y * Mathf.Abs(planes[i].normal.y)
                + e.z * Mathf.Abs(planes[i].normal.z);

            // Compute distance of box center from plane
            float s = Vector3.Dot(planes[i].normal, c) - planes[i].distance;

            // Intersection occurs when distance s falls within [-r,+r] interval
            intersect |= Mathf.Abs(s) <= r;
        }
        return intersect;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="i"></param>
    /// <returns></returns>
    public static Color ColorCycle(int i)
    {
        //float t = i % 7f / 3f;
        //float j = i % 10f / 9f + Mathf.Floor(t);

        //return Color.Lerp(Color.red, Color.Lerp(Color.green, Color.blue, j), i/2f);

        return new Color((i + 1) % 2f, (i + 1) % 4f / 3f, (i + 1) % 9f / 8f);
    }

    public static int NextMultiple(int value, int factor)
    {
        if (value < factor) return 0;
        float frac = (float)value / (float)factor - value;
        return Mathf.RoundToInt(value + (1f - frac) * factor);
    }
}