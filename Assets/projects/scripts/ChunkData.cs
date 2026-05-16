using System.Collections.Generic;
using UnityEngine;

public enum ChunkBrush
{
    Floor,
    Wood,
    Ice,
    Fragile,
    Void,
    IntactVase,
    CrackedVase,
    Wall,
    Entry,
    Exit,
    EraseObject
}

[System.Serializable]
public enum MovingPlatformType
{
    TriggeredOnce,
    AutoLoop
}

[System.Serializable]
public class ChunkTileData
{
    public Vector2Int position;
    public TileType type;
}

[System.Serializable]
public class ChunkObjectData
{
    public Vector2Int position;
    public WorldObjectType type;
    public GameObject prefab;
}

[System.Serializable]
public class MovingPlatformChunkData
{
    public MovingPlatformType platformType = MovingPlatformType.TriggeredOnce;
    public TileType tileType = TileType.Floor;
    public float moveSpeed = 1f;
    public List<Vector2Int> tileLocalCells = new List<Vector2Int> { Vector2Int.zero };
    public List<Vector2Int> pathCells = new List<Vector2Int> { Vector2Int.zero };
}

[System.Serializable]
public enum TrapGroupActionType
{
    Rotate,
    Move
}

[System.Serializable]
public class RotatingTrapStepData
{
    public TrapGroupActionType actionType = TrapGroupActionType.Rotate;
    public float deltaAngle = 90f;
    public float duration = 0.5f;
    public Vector3 targetPosition;
}

[System.Serializable]
public class RotatingTrapElementData
{
    public string name = "Element";
    public Vector3 localPosition;
}

[System.Serializable]
public class RotatingTrapGroupChunkData
{
    public string name = "Trap Group";
    public GameObject prefab;
    public Vector3 pivotPosition;
    public float startAngle;
    public bool loop = true;
    public List<RotatingTrapElementData> elements = new List<RotatingTrapElementData>();
    public List<RotatingTrapStepData> steps = new List<RotatingTrapStepData>
    {
        new RotatingTrapStepData()
    };
}

[CreateAssetMenu(fileName = "ChunkData", menuName = "Levels/Chunk Data")]
public class ChunkData : ScriptableObject
{
    [SerializeField] private Vector2Int gridSize = new Vector2Int(21, 21);
    [SerializeField] private Vector2Int entryCell;
    [SerializeField] private Vector2Int exitCell = new Vector2Int(9, 9);
    [SerializeField] private List<ChunkTileData> tiles = new List<ChunkTileData>();
    [SerializeField] private List<ChunkObjectData> objects = new List<ChunkObjectData>();
    [SerializeField] private List<MovingPlatformChunkData> movingPlatforms = new List<MovingPlatformChunkData>();
    [SerializeField] private List<RotatingTrapGroupChunkData> rotatingTrapGroups = new List<RotatingTrapGroupChunkData>();
    [SerializeField] private bool coordinatesCentered = true;

    public Vector2Int GridSize
    {
        get => gridSize;
        set
        {
            gridSize = new Vector2Int(Mathf.Max(1, value.x), Mathf.Max(1, value.y));
            ClampSpecialCells();
            RemoveOutOfBoundsData();
        }
    }

    public Vector2Int EntryCell
    {
        get => entryCell;
        set => entryCell = ClampToBounds(value);
    }

    public Vector2Int ExitCell
    {
        get => exitCell;
        set => exitCell = ClampToBounds(value);
    }

    public List<ChunkTileData> Tiles => tiles;
    public List<ChunkObjectData> Objects => objects;
    public List<MovingPlatformChunkData> MovingPlatforms => movingPlatforms;
    public List<RotatingTrapGroupChunkData> RotatingTrapGroups => rotatingTrapGroups;
    public Vector2Int MinCell => new Vector2Int(-Mathf.FloorToInt(gridSize.x / 2f), -Mathf.FloorToInt(gridSize.y / 2f));
    public Vector2Int MaxCell => new Vector2Int(MinCell.x + gridSize.x - 1, MinCell.y + gridSize.y - 1);

    public bool IsWithinBounds(Vector2Int cell)
    {
        Vector2Int minCell = MinCell;
        Vector2Int maxCell = MaxCell;
        return cell.x >= minCell.x && cell.y >= minCell.y && cell.x <= maxCell.x && cell.y <= maxCell.y;
    }

    public Vector2Int ClampToBounds(Vector2Int cell)
    {
        Vector2Int minCell = MinCell;
        Vector2Int maxCell = MaxCell;
        return new Vector2Int(
            Mathf.Clamp(cell.x, minCell.x, maxCell.x),
            Mathf.Clamp(cell.y, minCell.y, maxCell.y));
    }

    public TileType GetTile(Vector2Int cell)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i].position == cell)
                return tiles[i].type;
        }

        return TileType.Void;
    }

    public bool TryGetObject(Vector2Int cell, out WorldObjectType objectType)
    {
        for (int i = 0; i < objects.Count; i++)
        {
            if (objects[i].position == cell)
            {
                objectType = objects[i].type;
                return true;
            }
        }

        objectType = WorldObjectType.None;
        return false;
    }

    public GameObject GetObjectPrefab(Vector2Int cell)
    {
        for (int i = 0; i < objects.Count; i++)
        {
            if (objects[i].position == cell)
                return objects[i].prefab;
        }

        return null;
    }

    public void SetTile(Vector2Int cell, TileType tileType)
    {
        if (!IsWithinBounds(cell))
            return;

        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i].position != cell)
                continue;

            if (tileType == TileType.Void)
            {
                tiles.RemoveAt(i);
                return;
            }

            tiles[i].type = tileType;
            return;
        }

        if (tileType == TileType.Void)
            return;

        tiles.Add(new ChunkTileData
        {
            position = cell,
            type = tileType
        });
    }

    public void SetObject(Vector2Int cell, WorldObjectType objectType, GameObject prefabOverride = null)
    {
        if (!IsWithinBounds(cell))
            return;

        for (int i = 0; i < objects.Count; i++)
        {
            if (objects[i].position != cell)
                continue;

            if (objectType == WorldObjectType.None)
            {
                objects.RemoveAt(i);
                return;
            }

            objects[i].type = objectType;
            objects[i].prefab = objectType == WorldObjectType.Wall ? prefabOverride : null;
            return;
        }

        if (objectType == WorldObjectType.None)
            return;

        objects.Add(new ChunkObjectData
        {
            position = cell,
            type = objectType,
            prefab = objectType == WorldObjectType.Wall ? prefabOverride : null
        });
    }

    public void ApplyBrush(Vector2Int cell, ChunkBrush brush)
    {
        if (!IsWithinBounds(cell))
            return;

        switch (brush)
        {
            case ChunkBrush.Floor:
                SetTile(cell, TileType.Floor);
                break;
            case ChunkBrush.Wood:
                SetTile(cell, TileType.Wood);
                break;
            case ChunkBrush.Ice:
                SetTile(cell, TileType.Ice);
                break;
            case ChunkBrush.Fragile:
                SetTile(cell, TileType.Fragile);
                break;
            case ChunkBrush.Void:
                SetTile(cell, TileType.Void);
                SetObject(cell, WorldObjectType.None);
                break;
            case ChunkBrush.IntactVase:
                EnsureWalkableTile(cell);
                SetObject(cell, WorldObjectType.IntactVase);
                break;
            case ChunkBrush.CrackedVase:
                EnsureWalkableTile(cell);
                SetObject(cell, WorldObjectType.CrackedVase);
                break;
            case ChunkBrush.Wall:
                EnsureWalkableTile(cell);
                SetObject(cell, WorldObjectType.Wall);
                break;
            case ChunkBrush.Entry:
                EnsureWalkableTile(cell);
                EntryCell = cell;
                break;
            case ChunkBrush.Exit:
                EnsureWalkableTile(cell);
                ExitCell = cell;
                break;
            case ChunkBrush.EraseObject:
                SetObject(cell, WorldObjectType.None);
                break;
        }
    }

    public void EnsureWalkableTile(Vector2Int cell)
    {
        if (GetTile(cell) == TileType.Void)
            SetTile(cell, TileType.Floor);
    }

    public void ClearAll()
    {
        tiles.Clear();
        objects.Clear();
        movingPlatforms.Clear();
        rotatingTrapGroups.Clear();
        entryCell = Vector2Int.zero;
        exitCell = ClampToBounds(Vector2Int.zero);
    }

    private void ClampSpecialCells()
    {
        entryCell = ClampToBounds(entryCell);
        exitCell = ClampToBounds(exitCell);
    }

    private void RemoveOutOfBoundsData()
    {
        for (int i = tiles.Count - 1; i >= 0; i--)
        {
            if (!IsWithinBounds(tiles[i].position))
                tiles.RemoveAt(i);
        }

        for (int i = objects.Count - 1; i >= 0; i--)
        {
            if (!IsWithinBounds(objects[i].position))
                objects.RemoveAt(i);
        }
    }

    private void OnValidate()
    {
        gridSize = new Vector2Int(Mathf.Max(1, gridSize.x), Mathf.Max(1, gridSize.y));
        MigrateToCenteredCoordinatesIfNeeded();
        ClampSpecialCells();
        RemoveOutOfBoundsData();
        ValidateMovingPlatforms();
        ValidateRotatingTrapGroups();
    }

    private void MigrateToCenteredCoordinatesIfNeeded()
    {
        if (coordinatesCentered)
            return;

        Vector2Int offset = MinCell;

        for (int i = 0; i < tiles.Count; i++)
            tiles[i].position += offset;

        for (int i = 0; i < objects.Count; i++)
            objects[i].position += offset;

        entryCell += offset;
        exitCell += offset;
        coordinatesCentered = true;
    }

    private void ValidateMovingPlatforms()
    {
        for (int i = 0; i < movingPlatforms.Count; i++)
        {
            MovingPlatformChunkData movingPlatform = movingPlatforms[i];
            movingPlatform.moveSpeed = Mathf.Max(0.01f, movingPlatform.moveSpeed);
            if (movingPlatform.tileType == TileType.Void)
                movingPlatform.tileType = TileType.Floor;

            if (movingPlatform.tileLocalCells == null)
                movingPlatform.tileLocalCells = new List<Vector2Int>();
            if (movingPlatform.pathCells == null)
                movingPlatform.pathCells = new List<Vector2Int>();

            if (movingPlatform.tileLocalCells.Count == 0)
                movingPlatform.tileLocalCells.Add(Vector2Int.zero);
            if (movingPlatform.pathCells.Count == 0)
                movingPlatform.pathCells.Add(Vector2Int.zero);

            for (int j = 0; j < movingPlatform.pathCells.Count; j++)
                movingPlatform.pathCells[j] = ClampToBounds(movingPlatform.pathCells[j]);
        }
    }

    private void ValidateRotatingTrapGroups()
    {
        for (int i = 0; i < rotatingTrapGroups.Count; i++)
        {
            RotatingTrapGroupChunkData trapGroup = rotatingTrapGroups[i];
            if (trapGroup == null)
                continue;

            if (string.IsNullOrWhiteSpace(trapGroup.name))
                trapGroup.name = $"Trap Group {i + 1}";

            if (trapGroup.elements == null)
                trapGroup.elements = new List<RotatingTrapElementData>();
            if (trapGroup.steps == null)
                trapGroup.steps = new List<RotatingTrapStepData>();

            for (int j = 0; j < trapGroup.elements.Count; j++)
            {
                RotatingTrapElementData element = trapGroup.elements[j];
                if (element == null)
                    continue;

                if (string.IsNullOrWhiteSpace(element.name))
                    element.name = $"Element {j + 1}";
            }

            if (trapGroup.steps.Count == 0)
                trapGroup.steps.Add(new RotatingTrapStepData());

            for (int j = 0; j < trapGroup.steps.Count; j++)
            {
                RotatingTrapStepData step = trapGroup.steps[j];
                if (step == null)
                {
                    trapGroup.steps[j] = new RotatingTrapStepData();
                    step = trapGroup.steps[j];
                }

                step.duration = Mathf.Max(0.01f, step.duration);

                if (step.actionType == TrapGroupActionType.Move)
                {
                    step.targetPosition = new Vector3(
                        step.targetPosition.x,
                        step.targetPosition.y,
                        step.targetPosition.z);
                }
            }
        }
    }
}
