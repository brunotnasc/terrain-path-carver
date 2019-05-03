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
