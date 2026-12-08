using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Retains depth haze while making distant cliffs readable on the flat preview.</summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public sealed class CameraFogOverride : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float densityMultiplier = 0.30f;
    private Camera view;
    private float previousDensity;
    private bool applied;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        RenderPipelineManager.beginCameraRendering += Begin;
        RenderPipelineManager.endCameraRendering += End;
    }
    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Begin;
        RenderPipelineManager.endCameraRendering -= End;
        Restore();
    }
    private void Begin(ScriptableRenderContext context, Camera camera)
    {
        if (camera != view || applied) return;
        previousDensity = RenderSettings.fogDensity;
        RenderSettings.fogDensity = previousDensity * densityMultiplier;
        applied = true;
    }
    private void End(ScriptableRenderContext context, Camera camera)
    {
        if (camera == view) Restore();
    }
    private void Restore()
    {
        if (!applied) return;
        RenderSettings.fogDensity = previousDensity;
        applied = false;
    }
}
