using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Utils
{
    /// <summary>
    /// 
    /// </summary>
    public static class Helper
    {
        public static bool IsNullOrEmpty<T>(this IEnumerable<T> e)
        {
            return e == null || !e.Any();
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class BezierUtils
    {
        /// <summary>
        /// https://www.iquilezles.org/www/articles/bezierbbox/bezierbbox.htm
        /// </summary>
        public static Vector2 GetMinMaxFromQuadraticBezier(float p0, float p1, float p2)
        {
            float min = Mathf.Min(p0, p2);
            float max = Mathf.Max(p0, p2);
            if (p1 < min || p1 > max)
            {
                float t = Mathf.Clamp01((p0 - p1) / (p0 - 2f * p1 + p2));
                float s = 1f - t;
                float q = s * s * p0 + 2.0f * s * t * p1 + t * t * p2;
                min = Mathf.Min(min, q);
                max = Mathf.Max(max, q);
            }
            return new Vector2(min, max);
        }

        /// <summary>
        /// https://www.iquilezles.org/www/articles/bezierbbox/bezierbbox.htm
        /// </summary>
        public static Vector2 GetMinMaxFromCubicBezier(float p0, float p1, float p2, float p3)
        {
            float min = Mathf.Min(p0, p3);
            float max = Mathf.Max(p0, p3);
            float a = p3 - p0 + 3f * (p1 - p2);
            float b = p0 - 2f * p1 + p2;
            float c = p1 - p0;
            float delta = b * b - a * c;
            if (delta > 0f)
            {
                void Solve(float x)
                {
                    float t = (-b + x) / a;
                    if (t > 0 && t < 1)
                    {
                        float s = 1 - t;
                        float q = s * s * s * p0 + 3f * s * s * t * p1 + 3f * s * t * t * p2 + t * t * t * p3;
                        min = Mathf.Min(min, q);
                        max = Mathf.Max(max, q);
                    }
                }
                delta = Mathf.Sqrt(delta);
                Solve(+delta);
                Solve(-delta);
            }
            return new Vector2(min, max);
        }

        public static float Coarse2DCurveLength(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            return 0.66667f * (d - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude + (d - c).magnitude);
        }

        public static float Coarse2DCurveLength(Vector2 a, Vector2 b, Vector2 c)
        {
            return 0.66667f * (c - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude);
        }

        public static float Coarse3DCurveLength(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            return 0.66667f * (d - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude + (d - c).magnitude);
        }

        public static float Coarse3DCurveLength(Vector3 a, Vector3 b, Vector3 c)
        {
            return 0.66667f * (c - a).magnitude + 0.33333f * ((b - a).magnitude + (c - b).magnitude);
        }

        public static IEnumerable<GenericBezierSpline> ToQuadratic3D(this IEnumerable<GenericBezierSpline> genericSplines)
        {
            /// Short way
            return genericSplines.Select(
                p => p is QuadraticBezierSpline3D ? p : new QuadraticBezierSpline3D(p as CubicBezierSpline3D) as GenericBezierSpline);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class FileUtils
    {
        public static string ReadToEnd(string filepath)
        {
            try
            {
                using (StreamReader sr = new StreamReader(filepath))
                {
                    return sr.ReadToEnd();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                return null;
            }
        }

        public static void WriteToFile(string filepath, string content)
        {
            try
            {
                using (StreamWriter sr = new StreamWriter(filepath, false))
                {
                    sr.Write(content);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class JSONUtils
    {
        public static string Serialize<T>(T _object, TypeNameHandling naming = TypeNameHandling.All, Formatting format = Formatting.Indented)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                TypeNameHandling = naming,
                Formatting = format
            };
            return JsonConvert.SerializeObject(_object, settings);
        }

        public static T Deserialize<T>(string json, TypeNameHandling naming = TypeNameHandling.All, Formatting format = Formatting.Indented)
        {
            JsonSerializerSettings settings = new JsonSerializerSettings
            {
                TypeNameHandling = naming,
                Formatting = format
            };
            return JsonConvert.DeserializeObject<T>(json, settings);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class VectorExtensions
    {
        public static Vector2 XY(this Vector3 vec)
        {
            return new Vector2(vec.x, vec.y);
        }

        public static Vector2 XZ(this Vector3 vec)
        {
            return new Vector2(vec.x, vec.z);
        }

        public static Vector2 YZ(this Vector3 vec)
        {
            return new Vector2(vec.y, vec.z);
        }

        public static Vector2 XY(this Vector4 vec)
        {
            return new Vector2(vec.x, vec.y);
        }

        public static Vector2 XZ(this Vector4 vec)
        {
            return new Vector2(vec.x, vec.z);
        }

        public static Vector2 YZ(this Vector4 vec)
        {
            return new Vector2(vec.y, vec.z);
        }

        public static Vector3 XYZ(this Vector4 vec)
        {
            return vec; //new Vector3(vec.x, vec.y, vec.z);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class MathUtils
    {
        public static float Smootherstep(float a, float b, float v)
        {
            float x = Mathf.Clamp01((v - a) / (b - a));
            return x * x * x * (x * (x * 6f - 15f) + 10f);
        }

        public static float Smoothstep(float a, float b, float v)
        {
            float x = Mathf.Clamp01((v - a) / (b - a));
            return x * x * (3f - 2f * x);
        }

        public static float Cross2D(Vector2 a, Vector2 b)
        {
            return a.x * b.y - a.y * b.x;
        }

        /// <summary>
        ///  Expands around the center.
        /// </summary>
        /// <param name="r">Source Rect.</param>
        /// <param name="expansion">Expansion amount.</param>
        /// <returns>New expanded Rect.</returns>
        public static Rect Expand(this Rect r, float expansion)
        {
            Rect expanded = new Rect(r);
            expanded.size += new Vector2(expansion, expansion);
            expanded.center = r.center;
            return expanded;
        }

        public struct Matrix3x2
        {
            float[,] values;

            public Matrix3x2(Vector3 a, Vector3 b)
            {
                values = new float[3, 2];
                values[0, 0] = a.x;
                values[1, 0] = a.y;
                values[2, 0] = a.z;
                values[0, 1] = b.x;
                values[1, 1] = b.y;
                values[2, 1] = b.z;
            }

            public static Vector2 operator *(Vector3 vec, Matrix3x2 mat)
            {
                return new Vector2(
                    vec.x * mat.values[0, 0] + vec.y * mat.values[1, 0] + vec.z * mat.values[2, 0],
                    vec.x * mat.values[0, 1] + vec.y * mat.values[1, 1] + vec.z * mat.values[2, 1]);

            }
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class GlobalFlags
    {
        public const string BakeFlag = "BakePaths";
        public const string UpdateMeshesFlag = "UpdateMeshes";
        public const string LockScrollFlag = "LockScroll";
        public const string ReloadTerrainFlag = "ReloadTerrain";
        public const string ReloadTerrainMeshFlag = "ReloadTerrainMesh";
        public const string ReloadHeightmapFlag = "ReloadHeightmap";

        private static Dictionary<string, bool> m_flags = new Dictionary<string, bool>();

        public static void CreateFlag(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new System.ArgumentException("Invalid flag name!");
            if (!m_flags.ContainsKey(name)) m_flags.Add(name, false);
        }

        public static bool GetFlag(string name) { return m_flags[name]; }

        public static bool CheckFlag(string name, params System.Action[] actions)
        {
            if (m_flags[name])
            {
                foreach (System.Action a in actions) a.Invoke();
                m_flags[name] = false;
                return true;
            }
            return false;
        }

        public static void SetFlag(string name, bool value) { m_flags[name] = value; }

        public static void FlagOR(string name, bool value) { m_flags[name] |= value; }

        public static void FlagXOR(string name, bool value) { m_flags[name] ^= value; }

        public static void FlagAND(string name, bool value) { m_flags[name] &= value; }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class MeshGenerator
    {
        public delegate Vector3 CurveSampler(int curveIndex, float t);
        private delegate int SampleCountCalculator(int curveIndex);

        public enum PointShape { Sphere, Capsule, Cube }

        private static readonly Mesh SphereMesh;
        private static readonly Mesh CapsuleMesh;
        private static readonly Mesh CubeMesh;

        static MeshGenerator()
        {
            GameObject sphereGO = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            GameObject capsuleGO = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            GameObject cubeGO = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SphereMesh = sphereGO.GetComponent<MeshFilter>().sharedMesh;
            CapsuleMesh = capsuleGO.GetComponent<MeshFilter>().sharedMesh;
            CubeMesh = cubeGO.GetComponent<MeshFilter>().sharedMesh;
            GameObject.Destroy(sphereGO);
            GameObject.Destroy(capsuleGO);
            GameObject.Destroy(cubeGO);
        }

        public static Mesh CreateMesh(List<Vector3> vertices, List<Vector3> normals, int[] indices, MeshTopology topology, int submeshIndex, bool markNoLongerReadable)
        {
            Mesh mesh = new Mesh();
            mesh.indexFormat = vertices.Count < (2 >> 16) ? UnityEngine.Rendering.IndexFormat.UInt16 : UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            if (normals != null) mesh.SetNormals(normals);
            mesh.SetIndices(indices, topology, submeshIndex);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(markNoLongerReadable);
            return mesh;
        }

        public static Mesh CreatePointMesh(List<Vector2> pointList, float pointSize, PointShape shape)
        {
            return CreatePointMesh(pointList.Select(v => new Vector3(v.x, v.y, 0f)).ToList(), pointSize, shape);
        }

        public static Mesh CreatePointMesh(List<Vector4> pointList, float pointSize, PointShape shape)
        {
            return CreatePointMesh(pointList.Select(v => new Vector3(v.x, v.y, v.z)).ToList(), pointSize, shape);
        }

        public static Mesh CreatePointMesh(List<Vector3> pointList, float pointSize, PointShape shape)
        {
            if (pointList == null) { Debug.LogError("Point List cannot be null!"); return null; }
            if (pointList.Count == 0) { Debug.LogError("Point List is empty!"); return null; }

            Mesh pointShapeMesh;
            switch (shape)
            {
                case PointShape.Cube: pointShapeMesh = CubeMesh; break;
                case PointShape.Sphere: pointShapeMesh = SphereMesh; break;
                case PointShape.Capsule: pointShapeMesh = CapsuleMesh; break;
                default: throw new System.ArgumentException("Invalid Vertex Shape (" + shape.ToString() + ")!");
            }

            Vector3[] shapeVertices = pointShapeMesh.vertices;
            Vector3[] shapeNormals = pointShapeMesh.normals;
            int[] shapeIndices = pointShapeMesh.GetIndices(0);

            List<Vector3> meshVertices = new List<Vector3>(pointList.Count * shapeVertices.Length);
            List<Vector3> meshNormals = new List<Vector3>(pointList.Count * shapeNormals.Length);
            List<int> meshIndices = new List<int>(pointList.Count * shapeIndices.Length);
            for (int i = 0; i < pointList.Count; i++)
            {
                meshVertices.AddRange(shapeVertices.Select(v => (v * pointSize) + pointList[i]));
                meshNormals.AddRange(shapeNormals);
                meshIndices.AddRange(shapeIndices.Select(index => index + shapeVertices.Length * i));
            }

            return CreateMesh(meshVertices, meshNormals, meshIndices.ToArray(), MeshTopology.Triangles, 0, true);
        }

        public static Mesh CreateLineMesh(List<Vector2> vertexList)
        {
            return CreateLineMesh(vertexList.Select(v => new Vector3(v.x, v.y, 0f)).ToList());
        }

        public static Mesh CreateLineMesh(List<Vector4> vertexList)
        {
            return CreateLineMesh(vertexList.Select(v => new Vector3(v.x, v.y, v.z)).ToList());
        }

        public static Mesh CreateLineMesh(List<Vector3> vertexList)
        {
            if (vertexList == null) { Debug.LogError("Vertex List cannot be null!"); return null; }
            if (vertexList.Count < 2) { Debug.LogError("Vertex List must have at least two vertices!"); return null; }

            int[] meshIndices = new int[(vertexList.Count - 1) * 2];

            for (int i = 0; i < vertexList.Count; i++)
            {
                if (i < (vertexList.Count - 1))
                {
                    meshIndices[i * 2] = i;
                    meshIndices[i * 2 + 1] = i + 1;
                }
            }

            return CreateMesh(vertexList, null, meshIndices, MeshTopology.Lines, 0, true);
        }


        public static Mesh CreateCurveMesh(GenericBezierSpline spline, float sampleDistance)
        {
            return CreateCurveMesh(spline, (int i) => CalculateCurveSampleCount(spline, i, sampleDistance));
        }

        public static Mesh CreateCurveMesh(GenericBezierSpline spline, int sampleCount)
        {
            return CreateCurveMesh(spline, (int i) => sampleCount);
        }

        private static Mesh CreateCurveMesh(GenericBezierSpline spline, SampleCountCalculator sampleCountCalculator)
        {
            if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

            List<Vector3> curveSampleList = new List<Vector3>(spline.CurveCount);
            for (int i = 0; i < spline.CurveCount; i++)
            {
                int sampleCount = sampleCountCalculator(i);
                for (int j = 0; j < sampleCount; j++)
                {
                    float t = (float)j / sampleCount;
                    curveSampleList.Add(spline.Evaluate(i, t));
                }
            }
            curveSampleList.Add(spline.Evaluate(spline.CurveCount - 1, 1f));
            return CreateLineMesh(curveSampleList);
        }


        public static Mesh CreateControlPolygonMesh(GenericBezierSpline spline)
        {
            if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

            IEnumerable<Vector3> ctrlPts = spline.GetControlPoints().Select(v => new Vector3(v.x, v.y, v.z));
            List<Vector3> meshVertexList = new List<Vector3>(ctrlPts);
            int[] meshIndices = new int[meshVertexList.Count * 2 - 2];
            for (int i = 0; i < (meshVertexList.Count - 1); i++)
            {
                int j = i * 2;
                meshIndices[j] = i;
                meshIndices[j + 1] = i + 1;
            }

            return CreateMesh(meshVertexList, null, meshIndices, MeshTopology.Lines, 0, true);
        }

        public static Mesh CreateBoundsMesh(GenericBezierSpline spline)
        {
            if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

            List<Vector3> meshVertexList = new List<Vector3>(spline.CurveCount * 8);
            int[] meshIndices = new int[spline.CurveCount * 24];

            void AddBounds(Bounds b)
            {
                int i = meshVertexList.Count / 8 * 24;
                int v = meshVertexList.Count;

                Vector3 e = b.extents;
                /// Right side
                meshVertexList.Add(b.center + new Vector3(+e.x, +e.y, +e.z));
                meshVertexList.Add(b.center + new Vector3(+e.x, -e.y, +e.z));
                meshVertexList.Add(b.center + new Vector3(+e.x, -e.y, -e.z));
                meshVertexList.Add(b.center + new Vector3(+e.x, +e.y, -e.z));
                /// Left side
                meshVertexList.Add(b.center + new Vector3(-e.x, +e.y, +e.z));
                meshVertexList.Add(b.center + new Vector3(-e.x, -e.y, +e.z));
                meshVertexList.Add(b.center + new Vector3(-e.x, -e.y, -e.z));
                meshVertexList.Add(b.center + new Vector3(-e.x, +e.y, -e.z));

                for (int k = 0; k < 4; k++)
                {
                    int kk = (k + 1) % 4;
                    meshIndices[i + 2 * k] = v + k;
                    meshIndices[i + 2 * k + 1] = v + kk;
                    meshIndices[i + 8 + 2 * k] = v + k + 4;
                    meshIndices[i + 8 + 2 * k + 1] = v + kk + 4;
                    meshIndices[i + 16 + 2 * k] = v + k;
                    meshIndices[i + 16 + 2 * k + 1] = v + k + 4;
                }
            }

            for (int i = 0; i < spline.CurveCount; i++)
            {
                AddBounds(spline.GetBounds(i));
            }

            return CreateMesh(meshVertexList, null, meshIndices, MeshTopology.Lines, 0, true);
        }

        public static Mesh CreateHandleLineMesh(GenericBezierSpline spline)
        {
            if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

            IEnumerable<Vector3> ctrlPts = spline.GetControlPoints().Select(v => new Vector3(v.x, v.y, v.z));
            List<Vector3> meshVertexList = new List<Vector3>(ctrlPts);
            int[] meshIndices = new int[spline.CurveCount * 4];
            for (int i = 0; i < spline.CurveCount; i++)
            {
                int j = i * 4;
                int k = i * spline.Degree;
                meshIndices[j] = k;
                meshIndices[j + 1] = k + 1;
                meshIndices[j + 2] = k + spline.Degree - 1;
                meshIndices[j + 3] = k + spline.Degree;
            }

            return CreateMesh(meshVertexList, null, meshIndices, MeshTopology.Lines, 0, true);
        }

        public static Mesh CreateTangentMesh(GenericBezierSpline spline, float sampleDistance, float lineSize)
        {
            return CreateSampleLineMesh(spline, sampleDistance, lineSize, spline.GetTangent);
        }

        public static Mesh CreateInclinationMesh(GenericBezierSpline spline, float sampleDistance, float lineSize)
        {
            return CreateSampleLineMesh(spline, sampleDistance, lineSize, spline.GetInclination);
        }

        public static Mesh CreateMidpointMesh(GenericBezierSpline spline, float pointSize)
        {
            if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

            List<Vector3> midPointList = new List<Vector3>(spline.CurveCount);
            for (int i = 0; i < spline.CurveCount; i++)
            {
                midPointList.Add(spline.Evaluate(i, 0.5f));
            }
            return CreatePointMesh(midPointList, pointSize, PointShape.Capsule);
        }

        public static Mesh CreateInflectionPointMesh(CubicBezierSpline spline, float pointSize)
        {
            if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

            List<Vector3> inflectionPointList = new List<Vector3>(spline.CurveCount);
            for (int i = 0; i < spline.CurveCount; i++)
            {
                try
                {
                    foreach (float infPt in spline.GetInflectionPoints(i).Distinct())
                    {
                        inflectionPointList.Add(spline.Evaluate(i, infPt));
                    }
                }
                catch (System.Exception) { /*Debug.LogException(e);*/ }
            }
            if (inflectionPointList.Count == 0) return null; /// No inflection points
            else return CreatePointMesh(inflectionPointList, pointSize, PointShape.Cube);
        }


        public static Mesh CreateSampleLineMesh(GenericBezierSpline spline, float sampleDistance, float lineSize, CurveSampler sampler)
        {
            return CreateSampleLineMesh(spline, lineSize, sampler, (int i) => CalculateCurveSampleCount(spline, i, sampleDistance));
        }

        public static Mesh CreateSampleLineMesh(GenericBezierSpline spline, int sampleCount, float lineSize, CurveSampler sampler)
        {
            return CreateSampleLineMesh(spline, lineSize, sampler, (int i) => sampleCount);
        }

        private static Mesh CreateSampleLineMesh(GenericBezierSpline spline, float lineSize, CurveSampler sampler, SampleCountCalculator sampleCountCalculator)
        {
            if (spline.CurveCount < 1) { Debug.LogError("Spline has no curves!"); return null; }

            int count = spline.CurveCount * 2 * 3; /// min count
            List<Vector3> meshVertexList = new List<Vector3>(count);
            List<int> meshIndices = new List<int>(count);

            void SampleCurve(int i, float t)
            {
                Vector3 v = spline.Evaluate(i, t);
                Vector3 sample = sampler(i, t);
                int index = meshVertexList.Count;
                meshVertexList.Add(v);
                meshVertexList.Add(v + sample.normalized * lineSize);
                meshIndices.Add(index);
                meshIndices.Add(index + 1);
            }

            for (int i = 0; i < spline.CurveCount; i++)
            {
                int sampleCount = sampleCountCalculator(i);
                for (int j = 0; j < sampleCount; j++)
                {
                    float t = (float)j / sampleCount;
                    SampleCurve(i, t);
                }
            }
            SampleCurve(spline.CurveCount - 1, 1f);

            return CreateMesh(meshVertexList, null, meshIndices.ToArray(), MeshTopology.Lines, 0, true);
        }

        private static int CalculateCurveSampleCount(GenericBezierSpline spline, int curveIndex, float sampleDistance)
        {
            float length;
            if (spline is CubicBezierSpline2D)
            {
                Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XY);
                length = BezierUtils.Coarse2DCurveLength(p[0], p[1], p[2], p[3]);
            }
            else if (spline is CubicBezierSpline3D)
            {
                //Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XZ);
                Vector4[] p = spline.GetControlPoints(curveIndex);
                length = BezierUtils.Coarse3DCurveLength(p[0], p[1], p[2], p[3]);
            }
            else if (spline is QuadraticBezierSpline2D)
            {
                Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XY);
                length = BezierUtils.Coarse2DCurveLength(p[0], p[1], p[2]);
            }
            else if (spline is QuadraticBezierSpline3D)
            {
                //Vector2[] p = spline.GetPlanarProjection(curveIndex, ProjectionPlane.XZ);
                Vector4[] p = spline.GetControlPoints(curveIndex);
                length = BezierUtils.Coarse3DCurveLength(p[0], p[1], p[2]);
            }
            else
            {
                throw new System.InvalidOperationException("Unexpected spline type!");
            }

            return Mathf.CeilToInt(length / Mathf.Max(0.01f, sampleDistance));
        }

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
            grid.indexFormat = vertices.Length >= Mathf.Pow(2, 16) ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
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
            grid.indexFormat = vertices.Length >= Mathf.Pow(2, 16) ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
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

    /// <summary>
    /// 
    /// </summary>
    public static class TextureUtils
    {
        private static Texture2D m_transparentTex = null;
        public static Texture2D TransparentTex
        {
            get
            {
                if (m_transparentTex == null)
                {
                    m_transparentTex = new Texture2D(1, 1, TextureFormat.ARGB32, false, true);
                    m_transparentTex.SetPixel(0, 0, new Color(0, 0, 0, 0));
                    m_transparentTex.Apply(false, true);
                }
                return m_transparentTex;
            }
        }

        public static RenderTexture CreateRenderTexture(int width, int height, RenderTextureFormat format,
            RenderTextureReadWrite colorMode = RenderTextureReadWrite.Linear,
            FilterMode filterMode = FilterMode.Bilinear,
            TextureWrapMode wrapMode = TextureWrapMode.Clamp,
            int anisioLevel = 1,
            bool randomWrite = true)
        {
            RenderTexture tex = new RenderTexture(width, height, 0, format, colorMode)
            {
                enableRandomWrite = randomWrite,
                filterMode = filterMode,
                anisoLevel = anisioLevel,
                wrapMode = wrapMode
            };
            tex.Create();
            return tex;
        }

        public static void ExportRenderTexture(RenderTexture renderTex, string filepath, TextureFormat format)
        {
            RenderTexture activeRenderTarget = RenderTexture.active;
            RenderTexture.active = renderTex;
            Texture2D outTex = new Texture2D(renderTex.width, renderTex.height, format, false, true);
            outTex.ReadPixels(new Rect(0, 0, renderTex.width, renderTex.height), 0, 0);
            outTex.Apply();
            byte[] data = outTex.EncodeToJPG(100);
            System.IO.File.WriteAllBytes(filepath, data);

            RenderTexture.active = activeRenderTarget;
        }

        private static Material m_channelSelMat;
        private static Material ChannelSelectorMaterial
        {
            get
            {
                if (m_channelSelMat == null)
                    m_channelSelMat = Resources.Load<Material>("ChannelSelectorMaterial");
                return m_channelSelMat;
            }
        }

        public static RenderTexture GetChannels(RenderTexture source, Vector4 texChannels, bool returnTemporaryRenderTexture = true)
        {
            ChannelSelectorMaterial.SetVector("_Channels", texChannels);

            if ((texChannels.x + texChannels.y + texChannels.z + texChannels.w) < 2f)
            {
                ChannelSelectorMaterial.SetFloat("_MakeGrayscale", 1f);
            }
            else
            {
                ChannelSelectorMaterial.SetFloat("_MakeGrayscale", 0f);
            }

            RenderTexture activeRenderTarget = RenderTexture.active;
            RenderTexture destination;
            if (returnTemporaryRenderTexture)
            {
                destination = RenderTexture.GetTemporary(source.descriptor);
            }
            else
            {
                destination = new RenderTexture(source.descriptor);
                destination.Create();
            }
            Graphics.SetRenderTarget(destination);
            Graphics.Blit(source, ChannelSelectorMaterial);
            RenderTexture.active = activeRenderTarget;
            return destination;
        }
    }

    /// <summary>
    /// 
    /// </summary>
    public static class GUIUtils
    {
        public class ValueFieldConfig
        {
            public static ValueFieldConfig DefaultValueField => new ValueFieldConfig();
            public static ValueFieldConfig DefaultVectorField => new ValueFieldConfig() { labelStyle = VectorElementLabelStyle, fieldStyle = VectorElementFieldStyle };

            public bool ShowSlider { get; private set; }

            public bool showValue;
            public bool clampValue;
            public bool useMouseWheel;
            public float minValue;
            public float maxValue;
            public float defaultValue;
            public GUIStyle labelStyle;
            public GUIStyle fieldStyle;
            public GUIStyle sliderStyle;
            public GUIStyle thumbStyle;

            public ValueFieldConfig(bool showValue, bool showSlider, bool clampValue, bool useMouseWheel, float minValue, float maxValue, float defaultValue) : this()
            {
                this.ShowSlider = showSlider;
                this.showValue = showValue;
                this.clampValue = clampValue;
                this.useMouseWheel = useMouseWheel;
                this.minValue = minValue;
                this.maxValue = maxValue;
                this.defaultValue = defaultValue;
                sliderStyle = GUI.skin.horizontalSlider;
                thumbStyle = GUI.skin.horizontalSliderThumb;
            }

            public ValueFieldConfig()
            {
                ShowSlider = false;
                showValue = true;
                clampValue = false;
                useMouseWheel = true;
                labelStyle = ValueFieldLabelStyle;
                fieldStyle = ValueFieldStyle;
            }

            public void EnableSlider(float minValue, float maxValue, float defaultValue)
            {
                ShowSlider = true;
                this.minValue = minValue;
                this.maxValue = maxValue;
                this.defaultValue = defaultValue;
            }
        }

        public static ValueFieldConfig Slider(float minValue, float maxValue, float defaultValue, bool showValue = true)
        {
            return new ValueFieldConfig(showValue, true, true, true, minValue, maxValue, defaultValue);
        }

        #region CUSTOM STYLES
        public static GUIStyle BoldLabelStyle { get => GUI.skin.label.MakeBold(); }
        public static GUIStyle SectionTitleStyle { get => GetCustomStyle("sectionTitle"); set => SetCustomStyle("sectionTitle", value); }
        public static GUIStyle SubsectionTitleStyle { get => GetCustomStyle("subsectionTitle"); set => SetCustomStyle("subsectionTitle", value); }
        //public static GUIStyle VectorLabelStyle { get => ValueFieldLabelStyle; } // GetCustomStyle("vectorLabel"); set => SetCustomStyle("vectorLabel", value); }
        public static GUIStyle VectorElementLabelStyle { get => GetCustomStyle("vectorElementLabel"); set => SetCustomStyle("vectorElementLabel", value); }
        public static GUIStyle VectorElementFieldStyle { get => GetCustomStyle("vectorElementField"); set => SetCustomStyle("vectorElementField", value); }
        public static GUIStyle ValueFieldLabelStyle { get => GetCustomStyle("valueFieldLabel"); set => SetCustomStyle("valueFieldLabel", value); }
        public static GUIStyle AltValueFieldLabelStyle { get => GetCustomStyle("altValueFieldLabel"); set => SetCustomStyle("altValueFieldLabel", value); }
        public static GUIStyle ValueFieldStyle { get => GetCustomStyle("valueField"); set => SetCustomStyle("valueField", value); }
        public static GUIStyle ColorFieldValueStyle { get => GetCustomStyle("colorFieldValue"); set => SetCustomStyle("colorFieldValue", value); }
        public static GUIStyle ColorFieldStyle { get => GetCustomStyle("colorField"); set => SetCustomStyle("colorField", value); }
        //public static GUIStyle HorizontalSliderValueStyle { get => GetCustomStyle("horSliderValue"); set => SetCustomStyle("horSliderValue", value); }
        public static GUIStyle TooltipBoxStyle { get => GetCustomStyle("tooltipBox"); set => SetCustomStyle("tooltipBox", value); }
        public static GUIStyle WarnButtonStyle { get => GetCustomStyle("warnButton"); set => SetCustomStyle("warnButton", value); }
        public static GUIStyle FPSDisplayStyle { get => GetCustomStyle("fpsDisplay"); set => SetCustomStyle("fpsDisplay", value); }

        public static GUIStyle GetCustomStyle(string styleName)
        {
            return GUI.skin.FindStyle(styleName);
        }

        public static void SetCustomStyle(string styleName, GUIStyle style)
        {
            for (int i = 0; i < GUI.skin.customStyles.Length; i++)
            {
                if (GUI.skin.customStyles[i].name.Equals(styleName))
                {
                    GUI.skin.customStyles[i] = new GUIStyle(style);
                    GUI.skin.customStyles[i].name = styleName;
                    break;
                }
            }
        }
        #endregion

        static GUIUtils()
        {
            /// Set transparent backgrounds to label styles
            SetTransparentBackground(SectionTitleStyle);
            SetTransparentBackground(SubsectionTitleStyle);
            //SetTransparentBackground(VectorLabelStyle);
            SetTransparentBackground(VectorElementLabelStyle);
            SetTransparentBackground(ValueFieldLabelStyle);
            SetTransparentBackground(AltValueFieldLabelStyle);
        }

        public static bool CheckGUIChange(params System.Action[] actions)
        {
            if (GUI.changed)
            {
                foreach (System.Action a in actions) a.Invoke();
                GUI.changed = false;
                return true;
            }
            return false;
        }

        public static bool CheckGUIChange(string[] flags, params System.Action[] actions)
        {
            if (CheckGUIChange(actions))
            {
                foreach (string flag in flags) GlobalFlags.SetFlag(flag, true);
                return true;
            }
            return false;
        }

        public static bool CheckGUIChange(string flags)
        {
            return CheckGUIChange(new string[] { flags });
        }

        private static void SetTransparentBackground(GUIStyle style)
        {
            style.normal.background = TextureUtils.TransparentTex;
            style.hover.background = TextureUtils.TransparentTex;
            style.active.background = TextureUtils.TransparentTex;
            style.focused.background = TextureUtils.TransparentTex;
            style.onNormal.background = TextureUtils.TransparentTex;
            style.onHover.background = TextureUtils.TransparentTex;
            style.onActive.background = TextureUtils.TransparentTex;
            style.onFocused.background = TextureUtils.TransparentTex;
        }

        public static GUIStyle MakeBold(this GUIStyle style) { return new GUIStyle(style) { fontStyle = FontStyle.Bold }; }

        public static bool DoButton(GUIContent content, GUIStyle buttonStyle = null, params System.Action[] actions)
        {
            if (GUILayout.Button(content, buttonStyle ?? GUI.skin.button))
            {
                foreach (System.Action a in actions) a.Invoke();
                return true;
            }
            return false;
        }

        public static bool DoButton(string label, GUIStyle buttonStyle = null, params System.Action[] actions)
        {
            return DoButton(new GUIContent(label, string.Empty), buttonStyle, actions);
        }


        public static bool DoToggleButton(GUIContent content, ref bool buttonStatus, System.Action action = null, params GUILayoutOption[] options)
        {
            GUIStyle style = new GUIStyle(GUI.skin.button);
            style.normal.textColor = buttonStatus ? Color.green : style.normal.textColor;
            style.hover.textColor = style.normal.textColor;
            if (GUILayout.Button(content, style, options))
            {
                buttonStatus = !buttonStatus;
                action?.Invoke();
            }
            return buttonStatus;
        }

        public static bool DoToggleButton(string label, ref bool buttonStatus, System.Action action = null, params GUILayoutOption[] options)
        {
            return DoToggleButton(new GUIContent(label, string.Empty), ref buttonStatus, action, options);
        }

        public static void DoToggleButtonAndField(GUIContent content, ref bool buttonStatus, bool enableFieldWhenButtonIsOn, System.Action doField)
        {
            bool guiEnabled = GUI.enabled;
            GUILayout.BeginHorizontal();
            GUI.enabled &= !(DoToggleButton(content, ref buttonStatus, null, GUILayout.Width(160)) ^ enableFieldWhenButtonIsOn);
            doField.Invoke();
            GUILayout.EndHorizontal();
            GUI.enabled = guiEnabled;
        }

        public static void DoToggleButtonAndField(string label, ref bool buttonStatus, bool enableFieldWhenButtonIsOn, System.Action doField)
        {
            DoToggleButtonAndField(new GUIContent(label, string.Empty), ref buttonStatus, enableFieldWhenButtonIsOn, doField);
        }

        public static void DoIntField(GUIContent content, ref int variable, ValueFieldConfig config = null)
        {
            config = config ?? ValueFieldConfig.DefaultValueField;

            GUILayout.BeginHorizontal();

            ///Label
            GUILayout.Box(content, config.labelStyle);  /// Use Box so the label style state changes on hover.

            /// Handles mouse wheel when hovering
            Event e = Event.current;
            if (config.useMouseWheel && e.isScrollWheel && GUILayoutUtility.GetLastRect().Contains(e.mousePosition))
            {
                e.Use();
                float WheelStrength = 0.05f * (e.shift ? 3f : 1f); /// 5%; 3 times more when shift is pressed.
                int delta = Mathf.RoundToInt(Mathf.Clamp(Mathf.Abs(variable) * WheelStrength * Mathf.Abs(e.delta.y), 1f, 10f) * -Mathf.Sign(e.delta.y));
                variable += delta;
                GUI.changed |= delta != 0;
            }

            /// Slider
            if (config.ShowSlider)
            {
                variable = Mathf.RoundToInt(GUILayout.HorizontalSlider(variable, config.minValue, config.maxValue, config.sliderStyle, config.thumbStyle));
            }

            /// Text Field
            if (config.showValue)
            {
                System.Globalization.CultureInfo culture = System.Globalization.CultureInfo.CreateSpecificCulture("en-US");
                string text = variable.ToString("G0", culture);
                text = GUILayout.TextField(text, config.fieldStyle);
                try
                {
                    variable = int.Parse(text, culture);
                }
                catch
                {
                    variable = Mathf.RoundToInt(config.defaultValue);
                }
            }

            if (config.clampValue)
            {
                variable = Mathf.RoundToInt(Mathf.Clamp(variable, config.minValue, config.maxValue)); /// Force clamp.
            }

            GUILayout.EndHorizontal();
        }

        public static void DoIntField(string label, ref int variable, ValueFieldConfig config = null)
        {
            DoIntField(new GUIContent(label, string.Empty), ref variable, config);
        }


        public static void DoFloatField(GUIContent content, ref float variable, ValueFieldConfig config = null)
        {
            config = config ?? ValueFieldConfig.DefaultValueField;

            GUILayout.BeginHorizontal();

            ///Label
            GUILayout.Box(content, config.labelStyle);  /// Use Box so the label style state changes on hover.

            /// Handles mouse wheel when hovering
            Event e = Event.current;
            if (config.useMouseWheel && e.isScrollWheel && GUILayoutUtility.GetLastRect().Contains(e.mousePosition))
            {
                e.Use();
                float WheelStrength = 0.05f * (e.shift ? 3f : 1f); /// 5%; 3 times more when shift is pressed.
                float delta = Mathf.Clamp(Mathf.Abs(variable) * WheelStrength * Mathf.Abs(e.delta.y), 0.05f, 10f) * -Mathf.Sign(e.delta.y);
                variable += delta;
                GUI.changed |= delta != 0f;
            }

            /// Slider
            if (config.ShowSlider)
            {
                variable = GUILayout.HorizontalSlider(variable, config.minValue, config.maxValue, config.sliderStyle, config.thumbStyle);
            }

            /// Text Field
            if (config.showValue)
            {
                System.Globalization.CultureInfo culture = System.Globalization.CultureInfo.CreateSpecificCulture("en-US");
                string text = variable.ToString("F03", culture);
                text = GUILayout.TextField(text, config.fieldStyle);
                try
                {
                    variable = float.Parse(text, culture);
                }
                catch
                {
                    variable = config.defaultValue;
                }
            }

            if (config.clampValue)
            {
                variable = Mathf.Clamp(variable, config.minValue, config.maxValue); /// Force clamp.
            }

            GUILayout.EndHorizontal();
        }

        public static void DoFloatField(string label, ref float variable, ValueFieldConfig config = null)
        {
            DoFloatField(new GUIContent(label, string.Empty), ref variable, config);
        }


        public static void DoVectorField(GUIContent content, ref Vector4 variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            float x = variable.x, y = variable.y, z = variable.z, w = variable.w;
            config = config ?? ValueFieldConfig.DefaultVectorField;
            labelStyle = labelStyle ?? ValueFieldLabelStyle;
            GUILayout.BeginHorizontal();
            GUILayout.Label(content, labelStyle, GUILayout.Width(labelStyle.fixedWidth - 40)); /// Reduces the width to better fit the last field (w)
            DoFloatField("x", ref x, config);
            DoFloatField("y", ref y, config);
            DoFloatField("z", ref z, config);
            DoFloatField("w", ref w, config);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            variable.x = x;
            variable.y = y;
            variable.z = z;
            variable.w = w;
        }

        public static void DoVectorField(GUIContent content, ref Vector3 variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            float x = variable.x, y = variable.y, z = variable.z;
            config = config ?? ValueFieldConfig.DefaultVectorField;
            GUILayout.BeginHorizontal();
            GUILayout.Label(content, labelStyle ?? ValueFieldLabelStyle);
            DoFloatField("x", ref x, config);
            DoFloatField("y", ref y, config);
            DoFloatField("z", ref z, config);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            variable.x = x;
            variable.y = y;
            variable.z = z;
        }

        public static void DoVectorField(GUIContent content, ref Vector2 variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            float x = variable.x, y = variable.y;
            config = config ?? ValueFieldConfig.DefaultVectorField;
            GUILayout.BeginHorizontal();
            GUILayout.Label(content, labelStyle ?? ValueFieldLabelStyle);
            DoFloatField("x", ref x, config);
            DoFloatField("y", ref y, config);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            variable.x = x;
            variable.y = y;
        }

        public static void DoVectorField(GUIContent content, ref Vector2Int variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            int x = variable.x, y = variable.y;
            config = config ?? ValueFieldConfig.DefaultVectorField;
            GUILayout.BeginHorizontal();
            GUILayout.Label(content, labelStyle ?? ValueFieldLabelStyle);
            DoIntField("x", ref x, config);
            DoIntField("y", ref y, config);
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            variable.x = x;
            variable.y = y;
        }

        public static void DoVectorField(string label, ref Vector4 variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            DoVectorField(new GUIContent(label, string.Empty), ref variable, labelStyle, config);
        }

        public static void DoVectorField(string label, ref Vector3 variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            DoVectorField(new GUIContent(label, string.Empty), ref variable, labelStyle, config);
        }

        public static void DoVectorField(string label, ref Vector2 variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            DoVectorField(new GUIContent(label, string.Empty), ref variable, labelStyle, config);
        }

        public static void DoVectorField(string label, ref Vector2Int variable, GUIStyle labelStyle = null, ValueFieldConfig config = null)
        {
            DoVectorField(new GUIContent(label, string.Empty), ref variable, labelStyle, config);
        }


        public static void DoHorizontalLabels(string[] labels, params GUILayoutOption[] labelOptions)
        {
            GUILayout.BeginHorizontal();
            foreach (string text in labels) GUILayout.Label(text, labelOptions);
            GUILayout.EndHorizontal();
        }

        public static void DoChannelSelector(string[] labels, ref Vector4 channels)
        {
            bool r = channels.x > 0, g = channels.y > 0, b = channels.z > 0, a = channels.w > 0;
            GUILayout.BeginHorizontal();
            DoToggleButton(labels[0], ref r);
            DoToggleButton(labels[1], ref g);
            DoToggleButton(labels[2], ref b);
            DoToggleButton(labels[3], ref a);
            GUILayout.EndHorizontal();
            channels.x = r ? 1f : 0f;
            channels.y = g ? 1f : 0f;
            channels.z = b ? 1f : 0f;
            channels.w = a ? 1f : 0f;
        }

        public static bool DoSectionTitle(bool foldout, string label)
        {
            return DoSectionTitle(foldout, label, SectionTitleStyle);
        }

        public static bool DoSectionTitle(bool foldout, string label, GUIStyle labelStyle)
        {
            GUIContent content = new GUIContent(label, "Click to " + (foldout ? "fold." : "unfold."));
            GUILayout.Box(content, labelStyle); /// Use Box so the label style state changes on hover.

            /// Handles mouse click when hovering
            Event e = Event.current;
            if (e.type == EventType.MouseUp && Input.GetKeyUp(KeyCode.Mouse0) && GUILayoutUtility.GetLastRect().Contains(e.mousePosition))
            {
                e.Use();
                foldout = !foldout;
            }
            return foldout;
        }

        public static void DoColorField(ref Color color, ref string hexString)
        {
            GUILayout.BeginHorizontal();
            int id = GUIUtility.GetControlID(FocusType.Keyboard) + 1;
            hexString = GUILayout.TextField(hexString, 9, ColorFieldValueStyle).ToUpper();
            Event e = Event.current;
            bool enter = e.isKey && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            bool parse = GUIUtility.keyboardControl != id || enter;
            if (parse)
            {
                if (ColorUtility.TryParseHtmlString(hexString, out Color outColor))
                {
                    if (color != outColor)
                    {
                        color = outColor;
                        GUI.changed = true; /// We have to force it.
                    }
                }
                else
                {
                    hexString = "#" + ColorUtility.ToHtmlStringRGBA(color); /// If the parse fails, resets the string.
                }
            }

            ShowColor(color);
            GUILayout.EndHorizontal();
        }

        public static void DoColorField(ref Vector4 color, ref string hexString)
        {
            Color auxColor = color;
            DoColorField(ref auxColor, ref hexString);
            color = auxColor;
        }

        private static void ShowColor(Color color)
        {
            /// Color
            Rect r1 = GUILayoutUtility.GetRect(GUIContent.none, ColorFieldStyle);
            Color hue = new Color(color.r, color.g, color.b, GUI.enabled ? 1f : 0.5f) * GUI.color;
            GUI.DrawTexture(r1, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, hue, 0, 2);

            /// Alpha
            Rect r2 = GUILayoutUtility.GetRect(GUIContent.none, ColorFieldStyle, GUILayout.Width(20));
            Color alpha = new Color(color.a, color.a, color.a, GUI.enabled ? 1f : 0.5f) * GUI.color;
            GUI.DrawTexture(r2, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, alpha, 0, 2);
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// 
    /// </summary>
    public static class EditorUtils
    {
        public static void DoPathLayout(GenericBezierSpline s)
        {
            if (s == null) return;

            DoOffsetLayout(s);
            DoPathElementLayout("Curve", ref s.renderCurve, s.curve);
            DoPathElementLayout("Handle Line", ref s.renderHandleLine, s.handleLine);
            DoPathElementLayout("Polyline", ref s.renderLine, s.line);
            DoPathElementLayout("Ctrl Poly", ref s.renderControlPolygon, s.controlPolygon);
            DoPathElementLayout("Bounds", ref s.renderBounds, s.bounds);
            DoPathElementLayout("Normal", ref s.renderNormal, s.normal);
            DoPathElementLayout("Tangent", ref s.renderTangent, s.tangent);
            DoPathElementLayout("Anchor", ref s.renderVertex, s.vertex);
            DoPathElementLayout("Handle", ref s.renderHandle, s.handle);
            DoPathElementLayout("Midpoint", ref s.renderMidpoint, s.midpoint);
            if (s is CubicBezierSpline)
            {
                CubicBezierSpline c = s as CubicBezierSpline;
                DoPathElementLayout("Inflection Point", ref c.renderInflectionPoint, c.inflectionPoint);
            }
        }

        private static void DoOffsetLayout(GenericBezierSpline s)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUI.indentLevel++;
            s.position = EditorGUILayout.Vector3Field("Offset", s.position);
            EditorGUI.indentLevel--;
            EditorGUILayout.EndHorizontal();
        }

        private static void DoPathElementLayout(string label, ref bool renderField, RenderableObject renderableObj)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUI.indentLevel++;
            EditorGUILayout.PrefixLabel(label);
            EditorGUI.indentLevel--;
            float w = EditorGUIUtility.currentViewWidth - EditorGUIUtility.labelWidth - 75;
            DoToggle("Render", ref renderField, w * 0.2f);
            DoToggle("Depth", ref renderableObj.depthTest, w * 0.2f);
            DoColor("Color", ref renderableObj.color, w * 0.6f);
            EditorGUILayout.EndHorizontal();
        }

        private static void DoToggle(string label, ref bool field, float width)
        {
            EditorGUILayout.LabelField(label, GUILayout.Width(width - 10));
            field = EditorGUILayout.Toggle(field, GUILayout.Width(10));
            EditorGUILayout.Space();
        }

        private static void DoColor(string label, ref Color field, float width)
        {
            EditorGUILayout.LabelField(label, GUILayout.Width(width * 0.2f));
            field = EditorGUILayout.ColorField(field, GUILayout.Width(width * 0.8f));
            EditorGUILayout.Space();
        }
    }
#endif
}

namespace MyGeometry
{
    /// <summary>
    /// 
    /// </summary>
    public struct LineSegment2D
    {
        public static float Tolerance = 1e-05f; // ~zero

        public readonly Vector2 a;
        public readonly Vector2 b;
        public readonly Vector2 ab;
        public readonly Vector2 abPerp;

        public LineSegment2D(Vector2 a, Vector2 b)
        {
            this.a = a;
            this.b = b;
            ab = b - a;
            abPerp = new Vector2(-ab.y, ab.x);
        }

        public float Dot(LineSegment2D other)
        {
            return ab.x * other.ab.x + ab.y * other.ab.y;
        }

        public float PerpDot(LineSegment2D other)
        {
            return abPerp.x * other.ab.x + abPerp.y * other.ab.y;
        }

        public float DotPerp(LineSegment2D other)
        {
            return ab.x * other.abPerp.x + ab.y * other.abPerp.y;
        }

        public bool IsParallel(LineSegment2D other)
        {
            return Mathf.Abs(PerpDot(other)) <= Tolerance;
        }

        public bool Intersects(LineSegment2D line)
        {
            if (IsParallel(line))
            {
                LineSegment2D ac = new LineSegment2D(a, line.a);
                float kac = PerpDot(ac);

                //float kac = abPerp.x * (line.a.x - a.x) + abPerp.y * (line.a.y - a.y);
                if (Mathf.Abs(kac) > Tolerance)
                {
                    /// Non collinear
                    return false;
                }
                else
                {
                    float t0 = Dot(ac) / Dot(this);
                    float t1 = t0 + Dot(line) / Dot(this);

                    /// true if t0..t1 overlaps 0..1
                    return
                        (t0 >= 0f && t0 <= 1f) ||              /// t0 in 0..1
                        (t0 < 0f && ((t1 - t0) >= (-t0))) ||   /// overlaps from the left
                        (t0 > 1f && ((t0 - t1) >= (t0 - 1f))); /// overlaps from the right
                }
            }
            else
            {
                float t = (line.abPerp.x * (line.a.x - a.x) + line.abPerp.y * (line.a.y - a.y)) / (DotPerp(line));
                float s = (abPerp.x * (a.x - line.a.x) + abPerp.y * (a.y - line.a.y)) / (PerpDot(line));
                return t >= 0f && t <= 1f && s >= 0f && s <= 1f;
            }
        }

        public bool Intersects(Rect rect)
        {
            if (rect.Contains(a) || rect.Contains(b))
            {
                return true;
            }

            /// Rect corners
            Vector2 c0 = new Vector2(rect.xMin, rect.yMin);
            Vector2 c1 = new Vector2(rect.xMax, rect.yMin);
            Vector2 c2 = new Vector2(rect.xMax, rect.yMax);
            Vector2 c3 = new Vector2(rect.xMin, rect.yMax);
            /// Rect sides
            LineSegment2D l0 = new LineSegment2D(c0, c1);
            LineSegment2D l1 = new LineSegment2D(c1, c2);
            LineSegment2D l2 = new LineSegment2D(c2, c3);
            LineSegment2D l3 = new LineSegment2D(c3, c0);

            return Intersects(l0) || Intersects(l1) || Intersects(l2) || Intersects(l3);
        }

        /// https://www.lucidar.me/en/mathematics/check-if-a-point-belongs-on-a-line-segment/
        public bool Contains(Vector2 point)
        {
            LineSegment2D ac = new LineSegment2D(a, point);
            if (!IsParallel(ac))
            {
                return false;
            }
            float kac = Dot(ac);
            float kab = Dot(this);
            return (0 <= kac) && (kac <= kab);
        }

        public bool Contains(LineSegment2D line)
        {
            return Contains(line.a) && Contains(line.b);
        }

        public bool IsContained(Rect rect)
        {
            return
                !(a.x < rect.xMin || a.x > rect.xMax || a.y < rect.yMin || a.y > rect.yMax ||
                  b.x < rect.xMin || b.x > rect.xMax || b.y < rect.yMin || b.y > rect.yMax);
        }
    }
}