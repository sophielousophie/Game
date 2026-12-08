using UnityEngine;

/// <summary>Keeps the bottom of the orthographic preview above the front ocean edge.</summary>
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]
public sealed class KeepSeaInFrame : MonoBehaviour
{
    [SerializeField] private float seaHeight = -0.24f;
    [SerializeField] private float frontWaterZ = -10f;
    [SerializeField, Min(0f)] private float surfaceMargin = 0.40f;
    private Camera view;

    private void LateUpdate() => ConstrainFrame();

    public void ConstrainFrame()
    {
        if (view == null) view = GetComponent<Camera>();
        if (!view.orthographic) return;
        Ray bottom = view.ViewportPointToRay(new Vector3(.5f, 0f, 0f));
        if (Mathf.Abs(bottom.direction.z) < .0001f) return;
        float distance = (frontWaterZ - bottom.origin.z) / bottom.direction.z;
        if (distance < 0f) return;
        float bottomHeight = bottom.GetPoint(distance).y;
        float minimum = seaHeight + surfaceMargin;
        if (bottomHeight < minimum)
            transform.position += Vector3.up * (minimum - bottomHeight);
    }
}
