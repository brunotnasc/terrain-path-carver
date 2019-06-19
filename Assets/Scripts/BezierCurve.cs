using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BezierCurve : MonoBehaviour
{
    public List<Vector3> ControlPoints { get; private set; }

    public void Generate2DCurveFrom3DAnchors(List<Vector3> anchors)
    {
        if (anchors == null || anchors.Count < 2)
        {
            Debug.LogError("Anchors list too small (" + anchors?.Count + ")");
        }

        List<Vector2> initialPoints = new List<Vector2>(anchors.Count);
        initialPoints.Add(new Vector2(0, anchors[0].y));

        for (int i = 1; i < anchors.Count; i++)
        {
            Vector2 a = new Vector2(anchors[i - 1].x, anchors[i - 1].z);
            Vector2 b = new Vector2(anchors[i].x, anchors[i].z);
            float distance = Vector2.Distance(a, b);
            initialPoints.Add(new Vector2(initialPoints[i - 1].x + distance, anchors[i].y));
        }

        int pointsCount = (initialPoints.Count - 1) * 3 + 1; /// Anchors and handles (all control points)
        ControlPoints = new List<Vector3>(pointsCount);
    }
}
