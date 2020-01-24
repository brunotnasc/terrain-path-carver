using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 
/// </summary>
public class PathBinder
{
    private readonly CubicBezierSpline source;
    public QuadraticBezierSpline Target { get; private set; }

    public PathBinder(CubicBezierSpline3D source, QuadraticBezierSpline3D target)
    {
        this.source = source;
        this.Target = target;

        //source.vertex = target.vertex;
        //source.line = target.line;
        source.curve = target.curve;
        //source.controlPolygon = target.controlPolygon;
        //source.handle = target.handle;
        //source.handleLine = target.handleLine;
        //source.midpoint = target.midpoint;
        source.tangent = target.tangent;
        source.normal = target.normal;
        source.bounds = target.bounds;
    }

    public PathBinder(CubicBezierSpline2D source, QuadraticBezierSpline2D target)
    {
        this.source = source;
        this.Target = target;
    }

    public void UpdateCurve()
    {
        Target.Clear();
        Target.ConvertCubicToQuadratic(source);
        //UpdateMeshes();
    }

    public void UpdateConfig()
    {
        Target.isActive = source.isActive;
        Target.position = source.position;
        Target.rotation = source.rotation;
        Target.scale = source.scale;
    }

    public void UpdateMeshes()
    {
        Target.meshPointSize = source.meshPointSize;
        Target.meshSampleDistance = source.meshSampleDistance;
        Target.UpdateMeshes();
    }
}
