using UnityEngine;

public class MovingPlatformTile : MonoBehaviour
{
    private MovingPlatformGroup group;
    private Vector2Int localCell;

    public MovingPlatformGroup Group => group;
    public Vector2Int LocalCell => localCell;

    public void Initialize(MovingPlatformGroup ownerGroup, Vector2Int cell, float cellSize)
    {
        group = ownerGroup;
        localCell = cell;
        transform.localPosition = new Vector3(cell.x * cellSize, 0f, cell.y * cellSize);
    }
}
