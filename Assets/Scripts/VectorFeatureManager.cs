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


namespace MyGeometry
{
    public struct LineSegment2D
    {
        public static float 

        public Vector2 a;
        public Vector2 b;

        public Vector2 Dir { get { return b - a; } }
        public Vector2 Perp { get { return new Vector2(-Dir.y, Dir.x); } }

        public LineSegment2D(Vector2 a, Vector2 b)
        {
            this.a = a;
            this.b = b;
        }

        public float Dot(LineSegment2D other)
        {
            return Dir.x * other.Dir.x + Dir.y + other.Dir.y;
        }

        public float PerpDot(LineSegment2D other)
        {
            return Perp.x * other.Dir.x + Perp.y + other.Dir.y;
        }

        public float DotPerp(LineSegment2D other)
        {
            return Dir.x * other.Perp.x + Dir.y + other.Perp.y;
        }

        public bool IsParallel(LineSegment2D other)
        {
            return PerpDot(other) == 0f;
        }

        public bool Intersects(LineSegment2D other)
        {
            if (IsParallel(other))
            {

            }
            else
            {
                float t = (other.Perp.x * (other.a.x - a.x) + other.Perp.y * (other.a.y - a.y)) / (DotPerp(other));
                float s = (Perp.x * (a.x - other.a.x) + Perp.y * (a.y - other.a.y)) / (PerpDot(other));

                return t >= 0f && t <= 1f && s >= 0f && s <= 1f;
            }


        }

        public bool ContainsPoint(Vector2 point)
        {
            float t = 0f;
        }

    }
}