using UnityEngine;

public class MovingPlatformTile : MonoBehaviour
{
    private MovingPlatformGroup group;
    private Vector2Int localCell;
    private TileType tileType;

    public MovingPlatformGroup Group => group;
    public Vector2Int LocalCell => localCell;
    public TileType TileType => tileType;
    public bool IsIce => tileType == TileType.Ice;

    public void Initialize(MovingPlatformGroup ownerGroup, Vector2Int cell, float cellSize, TileType type)
    {
        group = ownerGroup;
        localCell = cell;
        tileType = type;
        transform.localPosition = new Vector3(cell.x * cellSize, 0f, cell.y * cellSize);
    }
}
