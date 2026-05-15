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

    private Vector3 followOffset;
    private Vector3 velocity;

    private void Start()
    {
        ResolveTarget();
        RecalculateOffset();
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
}
