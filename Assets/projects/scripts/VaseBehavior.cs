using System.Collections;
using UnityEngine;

public class VaseObstacle : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer skinnedMeshRenderer;
    [SerializeField] private int crackBlendShapeIndex = 0;
    [SerializeField] private float rockAngle = 15f;
    [SerializeField] private float rockDuration = 0.08f;

    private LevelData levelData;
    private Vector2Int cell;
    private bool isCracked;
    private Quaternion baseRotation;

    public bool IsCracked => isCracked;
    public Vector2Int Cell => cell;

    public void Initialize(Vector2Int cellPosition, bool cracked, LevelData data)
    {
        cell = cellPosition;
        levelData = data;
        baseRotation = transform.localRotation;
        isCracked = cracked;

        if (skinnedMeshRenderer != null)
            skinnedMeshRenderer.SetBlendShapeWeight(crackBlendShapeIndex, cracked ? 100f : 0f);

        levelData.RegisterVase(cell, this);
    }

    public void Crack(Vector2Int hitDirection)
    {
        if (isCracked)
            return;

        isCracked = true;
        levelData.MarkVaseCracked(cell);

        if (skinnedMeshRenderer != null)
            skinnedMeshRenderer.SetBlendShapeWeight(crackBlendShapeIndex, 100f);

        StopAllCoroutines();
        StartCoroutine(RockRoutine(hitDirection));
    }

    public void Consume()
    {
        levelData.RemoveVase(cell);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (levelData != null)
            levelData.UnregisterVaseRuntime(cell, this);
    }

    private IEnumerator RockRoutine(Vector2Int dir)
    {
        Quaternion target = baseRotation;

        if (dir == Vector2Int.up)
            target = baseRotation * Quaternion.Euler(-rockAngle, 0f, 0f);
        else if (dir == Vector2Int.down)
            target = baseRotation * Quaternion.Euler(rockAngle, 0f, 0f);
        else if (dir == Vector2Int.left)
            target = baseRotation * Quaternion.Euler(0f, 0f, rockAngle);
        else if (dir == Vector2Int.right)
            target = baseRotation * Quaternion.Euler(0f, 0f, -rockAngle);

        float t = 0f;

        while (t < rockDuration)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(baseRotation, target, t / rockDuration);
            yield return null;
        }

        t = 0f;

        while (t < rockDuration)
        {
            t += Time.deltaTime;
            transform.localRotation = Quaternion.Slerp(target, baseRotation, t / rockDuration);
            yield return null;
        }

        transform.localRotation = baseRotation;
    }
}
