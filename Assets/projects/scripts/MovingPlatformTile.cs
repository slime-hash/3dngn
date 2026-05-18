using UnityEngine;

public class MovingPlatformTile : MonoBehaviour
{
    private MovingPlatformGroup group;
    private Vector2Int localCell;
    private TileType tileType;
    private TileQuarterTurn rotation;
    private WoodTileVariant woodVariant;

    public MovingPlatformGroup Group => group;
    public Vector2Int LocalCell => localCell;
    public TileType TileType => tileType;
    public bool IsIce => tileType == TileType.Ice;
    public TileQuarterTurn Rotation => rotation;
    public WoodTileVariant WoodVariant => woodVariant;

    public void Initialize(MovingPlatformGroup ownerGroup, Vector2Int cell, float cellSize, TileType type, TileQuarterTurn quarterTurn, WoodTileVariant variant)
    {
        group = ownerGroup;
        localCell = cell;
        tileType = type;
        rotation = quarterTurn;
        woodVariant = variant;
        transform.localPosition = new Vector3(cell.x * cellSize, 0f, cell.y * cellSize);
        transform.localRotation = Quaternion.Euler(0f, MovingPlatformGroup.GetQuarterTurnDegrees(rotation), 0f);
    }
}
