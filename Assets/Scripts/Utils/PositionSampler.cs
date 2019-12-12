using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Camera))]
public abstract class PositionSampler : MonoBehaviour
{
    public Vector3 LastSampledPosition { get; private set; }
    protected Camera cam;

    void Start()
    {
        cam = GetComponent<Camera>();
        if (cam == null) throw new System.Exception("No Camera component found!");
        Initialize();
    }

    protected abstract void Initialize();
    protected abstract Vector3 SamplePositionAt(Vector2 screenSpacePosition);

    public Vector3 SampleScreenPosition(Vector2 screenSpacePosition)
    {
        LastSampledPosition = SamplePositionAt(screenSpacePosition);
        return LastSampledPosition;
    }
    public Vector3 SampleCursorPosition()
    {
        LastSampledPosition = SamplePositionAt(Input.mousePosition);
        return LastSampledPosition;
    }
}
