using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Samples and converts a pixel position to a world space position.
/// </summary>
public class WorldPositionSampler : PositionSampler
{
    public float LastLinearDepth { get; private set; }

    private Vector4[] sampledWorldSpacePosition;
    private ComputeBuffer positionOutBuffer;
    private ComputeShader screenSamplerCompute;
    private int sampleScreenKernel;

    protected override void Initialize()
    {
        if (cam.orthographic)
            Debug.LogWarning("Orthograpic Camera! The WorldPositionSampler is designed to work with a perspective projection camera.");
        cam.depthTextureMode = DepthTextureMode.Depth;
        sampledWorldSpacePosition = new Vector4[1];
        positionOutBuffer = new ComputeBuffer(1, sizeof(float) * 4);
        screenSamplerCompute = Resources.Load<ComputeShader>("ScreenToWorldConverter");
        sampleScreenKernel = screenSamplerCompute.FindKernel("SampleScreenPosition");
    }

    /// The camera must use Deferred Rendering or the shader must have a ShadowCaster pass 
    /// in order to the depth texture to be written. 
    /// https://docs.unity3d.com/Manual/SL-CameraDepthTexture.html
    protected override Vector3 SamplePositionAt(Vector2 screenSpacePosition)
    {
        Vector2 uv = new Vector2(screenSpacePosition.x / Screen.width, screenSpacePosition.y / Screen.height);
        uv.x = Mathf.Clamp01(uv.x);
        uv.y = Mathf.Clamp01(uv.y);

        screenSamplerCompute.SetVector("_SampleUV", uv);
        screenSamplerCompute.SetMatrix("_InvViewMatrix", cam.cameraToWorldMatrix);
        screenSamplerCompute.SetBuffer(sampleScreenKernel, "_PositionOutputBuffer", positionOutBuffer);
        screenSamplerCompute.Dispatch(sampleScreenKernel, 1, 1, 1);
        positionOutBuffer.GetData(sampledWorldSpacePosition);
        LastLinearDepth = sampledWorldSpacePosition[0].w;
        return sampledWorldSpacePosition[0];
    }

    private void OnDestroy()
    {
        positionOutBuffer?.Release();
    }
}

#if UNITY_EDITOR
[CustomEditor(typeof(WorldPositionSampler))]
public class WorldPositionSamplerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Label("Debug only", EditorStyles.boldLabel);
        GUI.enabled = false; // read only
        EditorGUILayout.Vector3Field("World Position", (target as WorldPositionSampler).LastSampledPosition);
        EditorGUILayout.FloatField("Linear Depth", (target as WorldPositionSampler).LastLinearDepth);
        GUI.enabled = true;
    }
}
#endif