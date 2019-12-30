using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class VectorFeatureManager : MonoBehaviour
{
    public int hashSize = 50;

    private Vector2 CellSize
    {
        get
        {
            return new Vector2(transform.lossyScale.x / hashSize, transform.lossyScale.z / hashSize);
        }
    }

    private List<int>[] hash;

    private int HashFunction(Vector3 point)
    {
        int x = Mathf.FloorToInt(point.x / CellSize.x);
        int y = Mathf.FloorToInt(point.y / CellSize.y);
        return y * hashSize + x;
    }

    private void BuildHash(List<Vector3> pointsList)
    {
        if (pointsList == null || pointsList.Count < 2) return;

        hash?.ToList().ForEach(cell => cell?.Clear());

        hash = new List<int>[hashSize * hashSize];
        for (int i = 0; i < hash.Length; i++)
        {
            hash[i] = new List<int>();
        }

        for (int i = 0; i < (pointsList.Count - 1); i++)
        {
            int cellIndexA = HashFunction(pointsList[i]);
            int cellIndexB = HashFunction(pointsList[i + 1]);

            if (cellIndexA < 0 || cellIndexA > (hash.Length - 1) || cellIndexB < 0 || cellIndexB > (hash.Length - 1))
            {
                throw new System.Exception("Cell index out of bounds: " + cellIndexA + " " + cellIndexB);
            }

            hash[cellIndexA].Add(i);


            if (cellIndexA != cellIndexB)
            {
                AddToIntersectingCells(pointsList[i], pointsList[i + 1]);
            }
        }
    }

    private void AddToIntersectingCells(Vector3 a, Vector3 b)
    {
        int cellIndexA = HashFunction(a);
        int cellIndexB = HashFunction(b);

        Vector2Int cellA = new Vector2Int(cellIndexA % hashSize, cellIndexA / hashSize);
        Vector2Int cellB = new Vector2Int(cellIndexB % hashSize, cellIndexB / hashSize);



        // TODO
    }

    //private Bounds GetCellBounds(Vector2Int cell)
    //{
    //    Bounds bounds = new Bounds(cell * CellSize, CellSize);
    //    return bounds;
    //}


}

public static class GeometryExtensions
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


namespace MyGeometry
{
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