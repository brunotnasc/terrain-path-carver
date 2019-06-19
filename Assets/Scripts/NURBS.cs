using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 
/// Author: Bruno Torres do Nascimento
/// Email: bruno.t.nasc@gmail.com
/// 
/// Sep 21 2018
/// 
/// 
/// ::: How to use :::
/// - Just add this script to a GameObject in a Scene in Unity.
/// - In the Game Window, enable the "Gizmos" by clicking on the button on the top right.
/// - Play the Scene.
/// - Click on the canvas to add Control Points.
/// - Change the type of curve and parameters in the Inspector.
/// - Press Space to clear.
/// 
/// </summary>

public class NURBS : MonoBehaviour
{
    public enum CurveType { Bezier, UniformBSpline, NonUniformBSpline, NURBS }
    public CurveType curveType = CurveType.UniformBSpline;

    [Range(1, 100)] public int steps = 40;

    public float gizmosRadius = 0.05f;
    public Color lineColor = Color.gray;
    public Color curveColor = Color.green;
    public Color ctrlPointColor = Color.white;

    [Space]
    public bool differentColorPerPatch = true;
    public bool drawCurve = true;
    public bool drawLines = true;
    public bool drawCtrlPoints = true;
    public bool drawCtrlPointsLabel = true;

    [Space]
    public int[] knotsVector; // non-uniform B-Spline
    public float[] weightsVector; // NURBS

    public List<Vector3> ControlPoints { get; set; }

    //    void Start()
    //    {
    //#if SPACE_3D
    //        ctrlPoints = new List<Vector3>();
    //#else
    //        ctrlPoints = new List<Vector2>();
    //#endif
    //    }

    //void Update()
    //{
    //    //if (Input.GetKeyDown(KeyCode.Mouse0))
    //    //{
    //    //    AddControlPoint();
    //    //}

    //    if (Input.GetKeyDown(KeyCode.Space))
    //    {
    //        ctrlPoints.Clear();
    //    }

    //}

    //void AddControlPoint()
    //{
    //    float w = Camera.main.pixelRect.width;
    //    float h = Camera.main.pixelRect.height;
    //    Vector3 mPos = Input.mousePosition;
    //    Vector2 wPos = Camera.main.ViewportToWorldPoint(new Vector2(mPos.x / w, mPos.y / h));

    //    ctrlPoints.Add(wPos);
    //}

    //public void Generate2DCurveFrom3DAnchors(List<Vector3> anchors)
    //{
    //    if (anchors == null || anchors.Count < 2)
    //    {
    //        Debug.LogError("Anchors list too small (" + anchors?.Count + ")");
    //    }

    //    List<Vector2> initialPoints = new List<Vector2>(anchors.Count);
    //    initialPoints.Add(new Vector2(0, anchors[0].y));

    //    for (int i = 1; i < anchors.Count; i++)
    //    {
    //        Vector2 a = new Vector2(anchors[i - 1].x, anchors[i - 1].z);
    //        Vector2 b = new Vector2(anchors[i].x, anchors[i].z);
    //        float distance = Vector2.Distance(a, b);
    //        initialPoints.Add(new Vector2(initialPoints[i - 1].x + distance, anchors[i].y));
    //    }

    //    int pointsCount = (initialPoints.Count - 1) * 3 + 1; /// Anchors and handles (all control points)
    //    ControlPoints = new List<Vector3>(pointsCount);
    //}

    private void OnGUI()
    {
        if (ControlPoints == null)
        {
            return;
        }

        for (int i = 0; i < ControlPoints.Count; i++)
        {
            if (drawCtrlPointsLabel)
            {
                Vector3 pos = Camera.main.WorldToScreenPoint(ControlPoints[i]);
                if (pos.z > 0) GUI.Label(new Rect(pos.x + 5, Camera.main.pixelHeight - pos.y + 5, 50f, 50f), i.ToString());
            }
        }
    }

    void OnDrawGizmos()
    {
        if (ControlPoints == null)
        {
            return;
        }

        for (int i = 0; i < ControlPoints.Count; i++)
        {
            if (drawLines && i < (ControlPoints.Count - 1))
            {
                Gizmos.color = lineColor;
                Gizmos.DrawLine(ControlPoints[i], ControlPoints[i + 1]);
            }

            if (drawCtrlPoints)
            {
                Gizmos.color = ctrlPointColor;
                Gizmos.DrawSphere(ControlPoints[i], gizmosRadius);
            }
        }

        if (drawCurve)
        {
            Gizmos.color = curveColor;
            switch (curveType)
            {
                case CurveType.Bezier:
                    DrawBezier();
                    break;
                case CurveType.UniformBSpline:
                    DrawUnifBSpline();
                    break;
                case CurveType.NonUniformBSpline:
                    DrawNonUnifBSpline();
                    break;
                case CurveType.NURBS:
                    DrawNURBS();
                    break;
            }
        }
    }

    #region DrawCurves
    /// <summary>
    /// Bezier
    /// </summary>
    void DrawBezier()
    {
        float increment = 1f / steps;

        /// Draw patches
        for (int i = 0; i < (ControlPoints.Count - 3); i += 3)
        {
            if (differentColorPerPatch) Gizmos.color = new Color(i % 4, (i + 1) % 4, (i + 2) % 4);

            /// Draw line segments
            for (float t = 0f; t < 1f; t += increment)
            {
                Vector3 pA = GetBezierPoint(i, i + 1, i + 2, i + 3, t);
                Vector3 pB = GetBezierPoint(i, i + 1, i + 2, i + 3, Mathf.Clamp01(t + increment));

                Gizmos.DrawLine(pA, pB);
            }
        }
    }

    /// <summary>
    /// Uniform B-Spline
    /// </summary>
    void DrawUnifBSpline()
    {
        float increment = 1f / steps;

        /// Draw patches
        for (int i = 0; i < (ControlPoints.Count - 3); i++)
        {
            if (differentColorPerPatch) Gizmos.color = new Color(i % 3, (i + 1) % 3, (i + 2) % 3);

            /// Draw line segments
            for (float t = 0f; t < 1f; t += increment)
            {
                Vector3 pA = GetBSplinePoint(i, i + 1, i + 2, i + 3, t);
                Vector3 pB = GetBSplinePoint(i, i + 1, i + 2, i + 3, Mathf.Clamp01(t + increment));
                Gizmos.DrawLine(pA, pB);
            }
        }
    }

    /// <summary>
    /// Non-uniform B-Spline
    /// </summary>
    void DrawNonUnifBSpline()
    {
        float increment = 1f / steps;

        /// Draw patches
        for (int i = 0; i < (knotsVector.Length - 3); i++)
        {
            if (differentColorPerPatch) Gizmos.color = new Color(i % 3, (i + 1) % 3, (i + 2) % 3);

            /// Draw line segments
            for (float t = 0f; t < 1f; t += increment)
            {
                Vector3 pA = GetBSplinePoint(knotsVector[i], knotsVector[i + 1], knotsVector[i + 2], knotsVector[i + 3], t);
                Vector3 pB = GetBSplinePoint(knotsVector[i], knotsVector[i + 1], knotsVector[i + 2], knotsVector[i + 3], Mathf.Clamp01(t + increment));
                Gizmos.DrawLine(pA, pB);
            }
        }
    }

    /// <summary>
    /// Non-uniform Rational Basis-Spline
    /// </summary>
    void DrawNURBS()
    {
        float increment = 1f / steps;

        /// Draw patches
        for (int i = 0; i < (knotsVector.Length - 3); i++)
        {
            if (differentColorPerPatch) Gizmos.color = new Color(i % 3, (i + 1) % 3, (i + 2) % 3);

            /// Draw line segments
            for (float t = 0f; t < 1f; t += increment)
            {
                Vector3 pA = GetNURBSPoint(knotsVector[i], knotsVector[i + 1], knotsVector[i + 2], knotsVector[i + 3], t);
                Vector3 pB = GetNURBSPoint(knotsVector[i], knotsVector[i + 1], knotsVector[i + 2], knotsVector[i + 3], Mathf.Clamp01(t + increment));
                Gizmos.DrawLine(pA, pB);
            }
        }
    }
    #endregion

    #region Math
    /// <summary>
    /// Returns a point in a patch of a Bezier curve.
    /// Calculates a point in the patch (p1, p2, p3, p4) parameterized by t.
    /// </summary>
    Vector3 GetBezierPoint(int p1, int p2, int p3, int p4, float t)
    {
        float c = (1f - t);
        return
            c * c * c * ControlPoints[p1] + /// (1 - t)^3
            3 * t * c * c * ControlPoints[p2] + /// 3t * (1 - t)^2
            3 * t * t * c * ControlPoints[p3] + /// 3t^2 * (1 - t)
            t * t * t * ControlPoints[p4];  /// t^3
    }

    /// <summary>
    /// Returns a point in a patch of a B-Spline curve.
    /// Calculates a point in the patch (p1, p2, p3, p4) parameterized by t.
    /// </summary>
    Vector3 GetBSplinePoint(int p1, int p2, int p3, int p4, float t)
    {
        return
            (1f / 6f) * t * t * t * ControlPoints[p1] + /// 1/6 * t^3
            (1f / 6f) * (-3 * t * t * t + 3 * t * t + 3 * t + 1) * ControlPoints[p2] + /// 1/6 * (-3t^3 + 3t^2 +3t + 1)
            (1f / 6f) * (3 * t * t * t - 6 * t * t + 4) * ControlPoints[p3] + /// 1/6 * (3t^3 - 6t^2 + 4)
            (1f / 6f) * (1 - t) * (1 - t) * (1 - t) * ControlPoints[p4];  /// 1/6 * (1 - t)^3
    }

    /// <summary>
    /// Returns a point in a patch of a Non-uniform Rational Basis-Spline (NURBS) curve.
    /// Calculates a point in the patch (p1, p2, p3, p4) parameterized by t.
    /// Each Control Point (P) has an associated Weight (W) that is multiplied with the Blending Function (B).
    /// </summary>
    Vector3 GetNURBSPoint(int p1, int p2, int p3, int p4, float t)
    {
        /// (Wi * Bi)
        Vector4 WB = new Vector4(
            (1f / 6f) * t * t * t * weightsVector[p1], /// 1/6 * t^3
            (1f / 6f) * (-3 * t * t * t + 3 * t * t + 3 * t + 1) * weightsVector[p2], /// 1/6 * (-3t^3 + 3t^2 +3t + 1)
            (1f / 6f) * (3 * t * t * t - 6 * t * t + 4) * weightsVector[p3], /// 1/6 * (3t^3 - 6t^2 + 4)
            (1f / 6f) * (1 - t) * (1 - t) * (1 - t) * weightsVector[p4]  /// 1/6 * (1 - t)^3
            );

        /// Sum (Wi * Bi * Pi)
        Vector3 a =
            WB.x * ControlPoints[p1] +
            WB.y * ControlPoints[p2] +
            WB.z * ControlPoints[p3] +
            WB.w * ControlPoints[p4];

        /// Sum (Wi * Bi)
        float b = WB.x + WB.y + WB.z + WB.w;

        return a / b;
    }
    #endregion
}
