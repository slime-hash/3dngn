using UnityEngine;

[DefaultExecutionOrder(100)]
public class SmoothCameraFollow : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private bool autoFindGridMover = true;

    [Header("Follow")]
    [SerializeField] private bool followVertical = false;
    [SerializeField] private float smoothTime = 0.2f;
    [SerializeField] private float maxSpeed = 50f;
    [SerializeField] private Vector3 additionalOffset;
    [SerializeField] private float catchUpSize = 6f;
    [SerializeField] private float catchUpDistance = 4f;
    [SerializeField] private float catchUpCurvePower = 2f;

    private Camera cachedCamera;
    private Vector3 followOffset;
    private Vector3 velocity;
    private float defaultOrthographicSize;
    private float sizeVelocity;

    private void Start()
    {
        cachedCamera = GetComponent<Camera>();
        ResolveTarget();
        RecalculateOffset();

        if (cachedCamera != null && cachedCamera.orthographic)
            defaultOrthographicSize = cachedCamera.orthographicSize;
    }

    private void LateUpdate()
    {
        ResolveTarget();
        if (target == null)
            return;

        Vector3 desiredPosition = target.position + followOffset + additionalOffset;

        if (!followVertical)
            desiredPosition.y = transform.position.y;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            smoothTime,
            maxSpeed);

        UpdateCameraSize(desiredPosition);
    }

    [ContextMenu("Recalculate Offset")]
    public void RecalculateOffset()
    {
        if (target == null)
            return;

        followOffset = transform.position - target.position;

        if (!followVertical)
            followOffset.y = transform.position.y;
    }

    private void ResolveTarget()
    {
        if (target != null || !autoFindGridMover)
            return;

        GridMovement gridMovement = FindFirstObjectByType<GridMovement>();
        if (gridMovement != null)
            target = gridMovement.transform;
    }

    private void UpdateCameraSize(Vector3 desiredPosition)
    {
        if (cachedCamera == null || !cachedCamera.orthographic)
            return;

        Vector3 sizeDelta = desiredPosition - transform.position;
        if (!followVertical)
            sizeDelta.y = 0f;

        float lagDistance = sizeDelta.magnitude;
        float normalizedLag = catchUpDistance > 0.001f
            ? Mathf.Clamp01(lagDistance / catchUpDistance)
            : 1f;
        float sizeBlend = Mathf.Pow(normalizedLag, Mathf.Max(1f, catchUpCurvePower));
        float desiredSize = Mathf.Lerp(defaultOrthographicSize, catchUpSize, sizeBlend);

        cachedCamera.orthographicSize = Mathf.SmoothDamp(
            cachedCamera.orthographicSize,
            desiredSize,
            ref sizeVelocity,
            smoothTime,
            maxSpeed);
    }
}
