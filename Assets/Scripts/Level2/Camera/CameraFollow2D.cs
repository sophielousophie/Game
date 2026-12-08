using UnityEngine;

public sealed class CameraFollow2D : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector2 offset = new Vector2(4f, 1.5f);
    [SerializeField, Min(0.01f)] private float smoothTime = 0.18f;
    [SerializeField] private float minimumX = 8f;
    [SerializeField] private bool limitVerticalPosition;
    [SerializeField] private float maximumY = 4f;

    private Vector3 velocity;
    private Transform temporaryTarget;

    public void SetTemporaryTarget(Transform value) => temporaryTarget = value;

    private void LateUpdate()
    {
        Transform followTarget = temporaryTarget != null ? temporaryTarget : target;
        if (followTarget == null)
        {
            return;
        }

        Vector3 desired = new Vector3(Mathf.Max(minimumX, followTarget.position.x + offset.x), followTarget.position.y + offset.y, transform.position.z);
        if (limitVerticalPosition) desired.y = Mathf.Min(desired.y, maximumY);
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}
