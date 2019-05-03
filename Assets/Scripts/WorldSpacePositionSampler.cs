using UnityEditor;
using UnityEngine;

/// <summary>
/// Samples and converts a pixel position to a world space position.
/// </summary>
[RequireComponent(typeof(Camera))]
public class WorldSpacePositionSampler : MonoBehaviour
{
    /// <summary>
    /// The last world space position sampled (without offset).
    /// </summary>
    public Vector3 LastWorldPosition { get; private set; }
    public float LastLinearDepth { get; private set; }

    private Camera cam;
    private Vector4[] sampledWorldSpacePosition;
    private ComputeBuffer positionOutBuffer;
    private ComputeShader screenSamplerCompute;
    private int sampleScreenKernel;

    public void Start()
    {
        cam = GetComponent<Camera>();
        cam.depthTextureMode = DepthTextureMode.Depth;

        sampledWorldSpacePosition = new Vector4[1];
        positionOutBuffer = new ComputeBuffer(1, sizeof(float) * 4);
        screenSamplerCompute = Resources.Load<ComputeShader>("ScreenToWorldConverter");
        sampleScreenKernel = screenSamplerCompute.FindKernel("SampleScreenPosition");
    }

    /// <summary>
    /// Samples a screen space position and converts it to a world space position, then returns the result without offset.
    /// </summary>
    /// <param name="screenSpacePosition">Position to be sampled.</param>
    /// <returns>World space position without offset.</returns>
    public Vector3 SampleScreenPosition(Vector2 screenSpacePosition)
    {
        SamplePositionAt(screenSpacePosition);
        return LastWorldPosition;
    }

    /// <summary>
    /// Samples a pixel at the current mouse position and converts it to a world space position, then returns the result without offset.
    /// </summary>
    /// <returns>World space position without offset.</returns>
    public Vector3 SampleCursorPosition()
    {
        SamplePositionAt(Input.mousePosition);
        return LastWorldPosition;
    }

    /// The terrain shader must use Deferred Rendering or have a ShadowCaster pass in order to the depth texture to be written. 
    /// https://docs.unity3d.com/Manual/SL-CameraDepthTexture.html
    private void SamplePositionAt(Vector2 screenSpacePosition)
    {
        if (cam == null)
        {
            throw new System.InvalidOperationException("Camera not set! Use the SetCamera method.");
        }

        Vector2 uv = new Vector2(screenSpacePosition.x / Screen.width, screenSpacePosition.y / Screen.height);
        uv.x = Mathf.Clamp01(uv.x);
        uv.y = Mathf.Clamp01(uv.y);

        screenSamplerCompute.SetVector("_SampleUV", uv);
        screenSamplerCompute.SetMatrix("_InvViewMatrix", cam.cameraToWorldMatrix);
        screenSamplerCompute.SetBuffer(sampleScreenKernel, "_PositionOutputBuffer", positionOutBuffer);

        screenSamplerCompute.Dispatch(sampleScreenKernel, 1, 1, 1);
        positionOutBuffer.GetData(sampledWorldSpacePosition);
        LastWorldPosition = sampledWorldSpacePosition[0];
        LastLinearDepth = sampledWorldSpacePosition[0].w;
    }

    private void OnDestroy()
    {
        positionOutBuffer?.Release();
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(WorldSpacePositionSampler))]
public class CursorPositionSamplerEditor : Editor
{
    private WorldSpacePositionSampler sampler;

    private void Awake()
    {
        sampler = target as WorldSpacePositionSampler;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Label("Debug only", EditorStyles.boldLabel);
        GUI.enabled = false; // read only
        EditorGUILayout.Vector3Field("World Position", sampler.LastWorldPosition);
        EditorGUILayout.FloatField("Linear Depth", sampler.LastLinearDepth);
        GUI.enabled = true;
    }
}
#endif