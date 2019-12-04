using System.Collections.Generic;
using UnityEngine;
using System.Linq;


public class CubicBezierSpline3D : CubicBezierSpline<Vector3D>
{

}

/// <summary>
/// 
/// </summary>
[System.Serializable]
public class Polyline2D : RenderableLine<Vector2D>
{
    public Polyline2D(Color lineColor, Color vertexColor) : base(lineColor, vertexColor)
    {
        CanvasPlaneNormal = -Vector3.forward; /// Camera looking at the forward (+Z) axis. Points laid in the XY plane.
    }

    public override void PushVertex(Vector2D vertex)
    {
        vertexList.Add(vertex);
    }

    public override void InsertVertex(int index, Vector2D vertex)
    {
        vertexList.Insert(index, vertex);
    }

    public override Vector2D PopVertex()
    {
        return RemoveVertex(vertexList.Count - 1);
    }

    public override Vector2D RemoveVertex(int index)
    {
        if (vertexList.Count == 0) throw new System.InvalidOperationException("Vertex List is empty!");
        Vector2 vertex = vertexList.Last();
        vertexList.RemoveAt(vertexList.Count - 1);
        return vertex;
    }

    public override void Clear()
    {
        vertexList.Clear();
    }

    public override void UpdateMeshes(float radius, int resolution)
    {
        line.Mesh = RenderableObject.CreateLineMesh(vertexList);
        vertices.Mesh = RenderableObject.CreateVertexMesh(vertexList, CanvasPlaneNormal, radius, resolution, 1f, PrimitiveType.Sphere);
    }
}