using System.Collections;
using UnityEngine;

public class FragileTile : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer skinnedMeshRenderer;
    [SerializeField] private int[] blendShapeIndices = { 0, 1, 2, 3, 4 };
    [SerializeField] private float armDelay = 0.5f;
    [SerializeField] private float shakeAngle = 6f;
    [SerializeField] private float shakeSpeed = 24f;
    [SerializeField] private float blendShapeDuration = 0.08f;

    private LevelData levelData;
    private Vector2Int cell;
    private bool isArmed;
    private bool isCollapsed;
    private Quaternion baseRotation;
    private Collider[] cachedColliders;

    public Vector2Int Cell => cell;
    public bool IsCollapsed => isCollapsed;

    public void Initialize(Vector2Int cellPosition, LevelData data)
    {
        cell = cellPosition;
        levelData = data;
        baseRotation = transform.localRotation;
        cachedColliders = GetComponentsInChildren<Collider>();
        ResetBlendShapes();
        levelData.RegisterFragileTile(cell, this);
    }

    public void OnPlayerStepped()
    {
        if (isArmed || isCollapsed)
            return;

        isArmed = true;
        StartCoroutine(CollapseRoutine());
    }

    private IEnumerator CollapseRoutine()
    {
        float elapsed = 0f;

        while (elapsed < armDelay)
        {
            elapsed += Time.deltaTime;
            float wave = Mathf.Sin(elapsed * shakeSpeed * Mathf.PI);
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, wave * shakeAngle);
            yield return null;
        }

        transform.localRotation = baseRotation;
        BeginCollapse();

        if (skinnedMeshRenderer != null)
        {
            for (int i = 0; i < blendShapeIndices.Length; i++)
            {
                int blendShapeIndex = blendShapeIndices[i];
                float t = 0f;

                while (t < blendShapeDuration)
                {
                    t += Time.deltaTime;
                    float weight = Mathf.Lerp(0f, 100f, t / blendShapeDuration);
                    skinnedMeshRenderer.SetBlendShapeWeight(blendShapeIndex, weight);
                    yield return null;
                }

                skinnedMeshRenderer.SetBlendShapeWeight(blendShapeIndex, 100f);
            }
        }

        Destroy(gameObject);
    }

    private void BeginCollapse()
    {
        if (isCollapsed)
            return;

        isCollapsed = true;
        transform.localRotation = baseRotation;
        DisableColliders();

        if (levelData != null)
        {
            levelData.UnregisterFragileTile(cell, this);
            levelData.RemoveTile(cell);
        }
    }

    private void ResetBlendShapes()
    {
        if (skinnedMeshRenderer == null)
            return;

        for (int i = 0; i < blendShapeIndices.Length; i++)
            skinnedMeshRenderer.SetBlendShapeWeight(blendShapeIndices[i], 0f);
    }

    private void DisableColliders()
    {
        if (cachedColliders == null)
            return;

        for (int i = 0; i < cachedColliders.Length; i++)
        {
            if (cachedColliders[i] != null)
                cachedColliders[i].enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (levelData != null)
            levelData.UnregisterFragileTileRuntime(cell, this);
    }
}
