using System.Collections;
using UnityEngine;

public class RotatingTrapGroup : MonoBehaviour
{
    private bool loop;
    private Coroutine rotationRoutine;
    private float cellSize = 1f;

    public void Initialize(RuntimeRotatingTrapGroupSnapshot snapshot, float gridCellSize)
    {
        if (snapshot == null)
            return;

        cellSize = gridCellSize;
        loop = snapshot.loop;
        transform.localPosition = ToWorldOffset(snapshot.pivotPosition);
        transform.localRotation = Quaternion.Euler(0f, snapshot.startAngle, 0f);
        EnsureKinematicRigidbody();

        BuildElements(snapshot);

        if (rotationRoutine != null)
            StopCoroutine(rotationRoutine);

        if (snapshot.steps.Count > 0)
            rotationRoutine = StartCoroutine(RotationRoutine(snapshot));
    }

    private void BuildElements(RuntimeRotatingTrapGroupSnapshot snapshot)
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
                Destroy(transform.GetChild(i).gameObject);
            else
                DestroyImmediate(transform.GetChild(i).gameObject);
        }

        for (int i = 0; i < snapshot.elements.Count; i++)
        {
            RuntimeRotatingTrapElementSnapshot element = snapshot.elements[i];
            GameObject child = snapshot.prefab != null
                ? Instantiate(snapshot.prefab, transform)
                : new GameObject(string.IsNullOrWhiteSpace(element.name) ? $"TrapElement_{i}" : element.name);

            child.transform.SetParent(transform, false);
            child.name = string.IsNullOrWhiteSpace(element.name) ? child.name : element.name;
            child.transform.localPosition = ToWorldOffset(element.localPosition);
            child.transform.localRotation = Quaternion.identity;

            TrapElementRuntime runtimeElement = child.GetComponent<TrapElementRuntime>();
            if (runtimeElement == null)
                runtimeElement = child.AddComponent<TrapElementRuntime>();
        }
    }

    private IEnumerator RotationRoutine(RuntimeRotatingTrapGroupSnapshot snapshot)
    {
        do
        {
            for (int i = 0; i < snapshot.steps.Count; i++)
                yield return ExecuteStep(snapshot.steps[i]);
        }
        while (loop);

        rotationRoutine = null;
    }

    private IEnumerator ExecuteStep(RuntimeRotatingTrapStepSnapshot step)
    {
        if (step.actionType == TrapGroupActionType.Move)
            yield return MoveStep(step);
        else
            yield return RotateStep(step);
    }

    private IEnumerator RotateStep(RuntimeRotatingTrapStepSnapshot step)
    {
        float startAngle = transform.localEulerAngles.y;
        float targetAngle = startAngle + step.deltaAngle;
        float duration = Mathf.Max(0.01f, step.duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float currentAngle = Mathf.LerpAngle(startAngle, targetAngle, t);
            transform.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
            yield return null;
        }

        transform.localRotation = Quaternion.Euler(0f, targetAngle, 0f);
    }

    private IEnumerator MoveStep(RuntimeRotatingTrapStepSnapshot step)
    {
        Vector3 startPosition = transform.localPosition;
        Vector3 targetPosition = ToWorldOffset(step.targetPosition);
        float duration = Mathf.Max(0.01f, step.duration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            transform.localPosition = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        transform.localPosition = targetPosition;
    }

    private Vector3 ToWorldOffset(Vector3 cellSpacePosition)
    {
        return new Vector3(cellSpacePosition.x * cellSize, cellSpacePosition.y, cellSpacePosition.z * cellSize);
    }

    private void EnsureKinematicRigidbody()
    {
        Rigidbody body = GetComponent<Rigidbody>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody>();

        body.isKinematic = true;
        body.useGravity = false;
    }
}
