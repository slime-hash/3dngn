using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MovingPlatformGroup : MonoBehaviour
{
    [SerializeField] private MovingPlatformType platformType = MovingPlatformType.TriggeredOnce;
    [SerializeField] private TileType tileType = TileType.Floor;
    [SerializeField] private List<Vector3> points = new List<Vector3>();
    [SerializeField] private float moveSpeed = 1f;
    [SerializeField] private MovingPlatformTile floorTileTemplate;
    [SerializeField] private MovingPlatformTile iceTileTemplate;

    private readonly List<MovingPlatformTile> spawnedTiles = new List<MovingPlatformTile>();
    private readonly Dictionary<Vector2Int, MovingPlatformTile> tilesByLocalCell = new Dictionary<Vector2Int, MovingPlatformTile>();

    private float cellSize = 1f;
    private Coroutine movementRoutine;
    private bool triggeredMoveStarted;
    private int passengerCount;

    public MovingPlatformType PlatformType => platformType;
    public TileType TileType => tileType;
    public bool IsIcePlatform => tileType == TileType.Ice;

    public void Initialize(RuntimeMovingPlatformSnapshot snapshot, float gridCellSize)
    {
        if (snapshot == null)
            return;

        platformType = snapshot.platformType;
        tileType = snapshot.tileType;
        moveSpeed = Mathf.Max(0.01f, snapshot.moveSpeed);
        cellSize = gridCellSize;
        passengerCount = 0;

        points.Clear();
        for (int i = 0; i < snapshot.pathCells.Count; i++)
        {
            Vector2Int cell = snapshot.pathCells[i];
            points.Add(new Vector3(cell.x * cellSize, 0f, cell.y * cellSize));
        }

        if (points.Count == 0)
            points.Add(transform.position);

        transform.position = points[0];
        BuildTiles(snapshot.tileLocalCells);

        if (movementRoutine != null)
            StopCoroutine(movementRoutine);

        if (platformType == MovingPlatformType.AutoLoop && points.Count > 1)
            movementRoutine = StartCoroutine(AutoLoopRoutine());
    }

    public bool TryGetTileAtLocalCell(Vector2Int localCell, out MovingPlatformTile tile)
    {
        return tilesByLocalCell.TryGetValue(localCell, out tile);
    }

    public Vector3 GetWorldPositionForLocalCell(Vector2Int localCell)
    {
        return transform.TransformPoint(new Vector3(localCell.x * cellSize, 0f, localCell.y * cellSize));
    }

    public void NotifyPassengerBoarded()
    {
        passengerCount++;

        if (platformType != MovingPlatformType.TriggeredOnce || triggeredMoveStarted || points.Count < 2)
            return;

        if (IsIcePlatform)
            return;

        triggeredMoveStarted = true;
        if (movementRoutine != null)
            StopCoroutine(movementRoutine);

        movementRoutine = StartCoroutine(TriggeredMoveRoutine());
    }

    public void NotifyPassengerLeft()
    {
        passengerCount = Mathf.Max(0, passengerCount - 1);

        if (platformType != MovingPlatformType.TriggeredOnce || triggeredMoveStarted || points.Count < 2)
            return;

        if (!IsIcePlatform || passengerCount > 0)
            return;

        triggeredMoveStarted = true;
        if (movementRoutine != null)
            StopCoroutine(movementRoutine);

        movementRoutine = StartCoroutine(TriggeredMoveRoutine());
    }

    // private void BuildTiles(List<Vector2Int> tileLocalCells)
    // {
    //     tilesByLocalCell.Clear();
    //     spawnedTiles.Clear();

    //     MovingPlatformTile template = ResolveTileTemplate();
    //     if (template == null)
    //         return;

    //     List<MovingPlatformTile> existingTiles = new List<MovingPlatformTile>(GetComponentsInChildren<MovingPlatformTile>(true));
    //     for (int i = 0; i < existingTiles.Count; i++)
    //     {
    //         if (existingTiles[i] == template)
    //             continue;

    //         if (Application.isPlaying)
    //             Destroy(existingTiles[i].gameObject);
    //         else
    //             DestroyImmediate(existingTiles[i].gameObject);
    //     }

    //     if (tileLocalCells == null || tileLocalCells.Count == 0)
    //         tileLocalCells = new List<Vector2Int> { Vector2Int.zero };

    //     for (int i = 0; i < tileLocalCells.Count; i++)
    //     {
    //         MovingPlatformTile tile = i == 0
    //             ? template
    //             : Instantiate(template, transform);

    //         tile.gameObject.SetActive(true);
    //         tile.Initialize(this, tileLocalCells[i], cellSize, tileType);
    //         tilesByLocalCell[tileLocalCells[i]] = tile;
    //         spawnedTiles.Add(tile);
    //     }
    // }

    private void BuildTiles(List<Vector2Int> tileLocalCells)
{
    tilesByLocalCell.Clear();
    spawnedTiles.Clear();

    MovingPlatformTile template = ResolveTileTemplate();
    if (template == null)
        return;

    List<MovingPlatformTile> existingTiles = new List<MovingPlatformTile>(GetComponentsInChildren<MovingPlatformTile>(true));
    for (int i = 0; i < existingTiles.Count; i++)
    {
        if (existingTiles[i] == template)
            continue;

        if (Application.isPlaying)
            Destroy(existingTiles[i].gameObject);
        else
            DestroyImmediate(existingTiles[i].gameObject);
    }

    if (tileLocalCells == null || tileLocalCells.Count == 0)
        tileLocalCells = new List<Vector2Int> { Vector2Int.zero };

    for (int i = 0; i < tileLocalCells.Count; i++)
    {
        MovingPlatformTile tile = Instantiate(template, transform);
        tile.gameObject.SetActive(true);
        tile.Initialize(this, tileLocalCells[i], cellSize, tileType);

        tilesByLocalCell[tileLocalCells[i]] = tile;
        spawnedTiles.Add(tile);
    }
}

    // private MovingPlatformTile ResolveTileTemplate()
    // {
    //     if (floorTileTemplate == null)
    //         floorTileTemplate = GetComponentInChildren<MovingPlatformTile>(true);

    //     MovingPlatformTile template = IsIcePlatform && iceTileTemplate != null
    //         ? iceTileTemplate
    //         : floorTileTemplate;

    //     if (template == null)
    //         return null;

    //     if (floorTileTemplate != null && floorTileTemplate != template)
    //         floorTileTemplate.gameObject.SetActive(false);
    //     if (iceTileTemplate != null && iceTileTemplate != template)
    //         iceTileTemplate.gameObject.SetActive(false);

    //     template.gameObject.SetActive(true);
    //     return template;
    // }

    private MovingPlatformTile ResolveTileTemplate()
{
    if (floorTileTemplate == null)
        floorTileTemplate = GetComponentInChildren<MovingPlatformTile>(true);

    MovingPlatformTile template = IsIcePlatform && iceTileTemplate != null
        ? iceTileTemplate
        : floorTileTemplate;

    if (template == null)
        return null;

    if (floorTileTemplate != null && floorTileTemplate != template)
        floorTileTemplate.gameObject.SetActive(false);
    if (iceTileTemplate != null && iceTileTemplate != template)
        iceTileTemplate.gameObject.SetActive(false);

    template.gameObject.SetActive(true);
    return template;
}

    private IEnumerator TriggeredMoveRoutine()
    {
        for (int i = 1; i < points.Count; i++)
            yield return MoveToPoint(points[i]);

        movementRoutine = null;
    }

    private IEnumerator AutoLoopRoutine()
    {
        int currentIndex = 0;
        int direction = 1;

        while (true)
        {
            int nextIndex = currentIndex + direction;

            if (nextIndex >= points.Count || nextIndex < 0)
            {
                direction *= -1;
                nextIndex = currentIndex + direction;
            }

            yield return MoveToPoint(points[nextIndex]);
            currentIndex = nextIndex;
        }
    }

    private IEnumerator MoveToPoint(Vector3 targetPosition)
    {
        while ((transform.position - targetPosition).sqrMagnitude > 0.0001f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                moveSpeed * Time.deltaTime);

            yield return null;
        }

        transform.position = targetPosition;
    }
}
