using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PathHash : MonoBehaviour
{
    public Vector2Int dimensions = Vector2Int.one;
    public Rect worldBounds;

    public class HashData
    {

    }
    /*
    public HashData CreateHash(IList<GenericBezierSpline> paths, Vector2Int hashDim, Rect worldBounds, float curveBoundsExpansion)
    {
        int curveCount = paths.Sum(p => p.CurveCount);

        

        /// Hash (cells) TODO
        Vector2Int[] hash = new Vector2Int[] { new Vector2Int(0, curveCount) };

        /// Hash Table TODO
        int[] hashTable = new int[curveCount];
        int curveIndex = 0;
        for (int i = 0; i < paths.Count; i++)
        {
            for (int j = 0; j < paths[i].CurveCount; j++)
            {
                int k = curveIndex + j;
                hashTable[k] = i + k * paths[i].Degree;
            }
            curveIndex += paths[i].CurveCount;
        }


        /// Hash Table TODO
        int[] hashTable = new int[curveCount];
        int curveIndex = 0;
        for (int i = 0; i < paths.Count; i++)
        {
            for (int j = 0; j < paths[i].CurveCount; j++)
            {
                int k = curveIndex + j;
                hashTable[k] = i + k * paths[i].Degree;
            }
            curveIndex += paths[i].CurveCount;
        }

    }
    */
}
