using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Utils;

/// <summary>
/// 
/// </summary>
public static class PathHash
{
    public static int LastPivotTableSize { get; private set; }
    public static int LastHashTableSize { get; private set; }
    public static int LastControlPointsCount { get; private set; }

    public class HashData
    {
        public readonly Vector2Int[] pivotTable;
        public readonly int[] hashTable;
        public readonly Vector4[] controlPoints;
        public readonly Vector2Int hashDimensions;
        public readonly Rect hashBounds;

        public HashData(Vector2Int[] pivotTable, int[] hashTable, Vector4[] controlPoints, Vector2Int hashDimensions, Rect hashBounds)
        {
            this.pivotTable = pivotTable;
            this.hashTable = hashTable;
            this.controlPoints = controlPoints;
            this.hashDimensions = hashDimensions;
            this.hashBounds = hashBounds;
        }
    }

    public static HashData DummyHash(IList<GenericBezierSpline> paths, Rect worldBounds)
    {
        int curveCount = paths.Sum(p => p.CurveCount);
        int ctrlPtCount = paths.Sum(p => p.vertexList.Count + p.handleList.Count);
        Vector2Int[] pivotTable = new Vector2Int[] { new Vector2Int(0, curveCount) }; /// Single cell
        int[] hashTable = new int[curveCount];
        List<Vector4> ctrlPts = new List<Vector4>(ctrlPtCount);
        int curveIndex = 0;
        foreach (GenericBezierSpline p in paths)
        {
            for (int i = 0; i < p.CurveCount; i++)
            {
                hashTable[curveIndex + i] = ctrlPts.Count + i * p.Degree;
            }
            curveIndex += p.CurveCount;
            Vector4 offset = new Vector4(p.position.x, p.position.y, p.position.z, 0f);
            ctrlPts.AddRange(p.GetControlPoints().Select(c => c + offset));
        }

        LastPivotTableSize = pivotTable.Length;
        LastHashTableSize = hashTable.Length;
        LastControlPointsCount = ctrlPts.Count;

        return new HashData(pivotTable, hashTable, ctrlPts.ToArray(), Vector2Int.one, worldBounds);
    }

    public static HashData CreateHash(IList<GenericBezierSpline> paths, Vector2Int hashDim, Rect worldBounds, float curveBoundsExpansion)
    {
        int curveCount = paths.Sum(p => p.CurveCount);
        int ctrlPtCount = paths.Sum(p => p.vertexList.Count + p.handleList.Count);

        List<(int curveId, Rect curveBounds)> curveData = new List<(int, Rect)>(curveCount);
        List<Vector4> ctrlPts = new List<Vector4>(ctrlPtCount);

        /// Hash bounds
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;

        /// Compile curve data
        for (int i = 0; i < paths.Count; i++)
        {
            GenericBezierSpline p = paths[i];
            Vector4 pathOffset = new Vector4(p.position.x, p.position.y, p.position.z, 0f);
            for (int j = 0; j < p.CurveCount; j++)
            {
                Rect r = p.GetRect(j).Expand(curveBoundsExpansion);
                r.position += pathOffset.XZ();
                min = Vector2.Min(min, r.min);
                max = Vector2.Max(max, r.max);
                curveData.Add((ctrlPts.Count + j * p.Degree, r));
            }
            ctrlPts.AddRange(p.GetControlPoints().Select(c => c + pathOffset));
        }

        /// Makes the hash as small as possible
        min = Vector2.Max(min, worldBounds.min);
        max = Vector2.Min(max, worldBounds.max);
        Rect hashBounds = new Rect(min, max - min);
        Vector2 hashCellSize = hashBounds.size / hashDim;

        /// Fills hash cells
        int hashTableSize = 0;
        List<int>[] hashCells = new List<int>[hashDim.x * hashDim.y];
        for (int k = 0; k < curveData.Count; k++)
        {
            (int curveId, Rect curveBounds) = curveData[k];
            for (int i = 0; i < hashDim.x; i++)
            {
                for (int j = 0; j < hashDim.y; j++)
                {
                    Rect cellBounds = new Rect(min + new Vector2(i, j) * hashCellSize, hashCellSize);
                    if (curveBounds.Overlaps(cellBounds))
                    {
                        int h = j * hashDim.x + i;
                        if (hashCells[h] == null) hashCells[h] = new List<int>(10);
                        hashCells[h].Add(curveId);
                        hashTableSize++;
                    }
                }
            }
        }

        /// Creates final pivot and hash tables
        Vector2Int[] pivotTable = new Vector2Int[hashDim.x * hashDim.y];
        int[] hashTable = new int[hashTableSize];

        int hashTableIndex = 0;
        for (int i = 0; i < pivotTable.Length; i++)
        {
            if (hashCells[i] == null)
            {
                pivotTable[i] = Vector2Int.zero;
            }
            else
            {
                int cellUsage = hashCells[i].Count;
                pivotTable[i] = new Vector2Int(hashTableIndex, cellUsage);
                System.Array.Copy(hashCells[i].ToArray(), 0, hashTable, hashTableIndex, cellUsage);
                hashTableIndex += cellUsage;
            }
        }

        LastPivotTableSize = pivotTable.Length;
        LastHashTableSize = hashTable.Length;
        LastControlPointsCount = ctrlPts.Count;

        return new HashData(pivotTable, hashTable, ctrlPts.ToArray(), hashDim, hashBounds);
    }
}
