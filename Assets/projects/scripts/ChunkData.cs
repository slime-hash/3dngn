using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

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
public enum TileQuarterTurn
{
    Deg0,
    Deg90,
    Deg180,
    Deg270
}

[System.Serializable]
public enum WoodTileVariant
{
    Variant1,
    Variant2,
    Variant3
}

[System.Serializable]
public enum MovingPlatformPathCellType
{
    Move,
    Pause
}

[System.Serializable]
public class ChunkTileData
{
    public Vector2Int position;
    public TileType type;
    public bool rotateY90;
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
    [System.Serializable]
    public class TileLocalCellData
    {
        public Vector2Int position;
        [FormerlySerializedAs("rotateY90")]
        [SerializeField, HideInInspector] private bool legacyRotateY90;
        public TileType tileType = TileType.Wood;
        public TileQuarterTurn rotation;
        public WoodTileVariant woodVariant;

        public void MigrateLegacyData()
        {
            if (legacyRotateY90 && rotation == TileQuarterTurn.Deg0)
                rotation = TileQuarterTurn.Deg90;

            legacyRotateY90 = false;
        }
    }

    [System.Serializable]
    public class PathCellData
    {
        [FormerlySerializedAs("cellType")]
        [SerializeField, HideInInspector] private MovingPlatformPathCellType legacyCellType = MovingPlatformPathCellType.Move;
        [FormerlySerializedAs("position")]
        [SerializeField, HideInInspector] private Vector2Int legacyPosition2D;
        public Vector3 position;
        public float moveSpeed = 10f;
        public bool pauseAfter;
        public float pauseDuration = 0.5f;

        public MovingPlatformPathCellType LegacyCellType => legacyCellType;

        public void ClearLegacyCellType()
        {
            legacyCellType = MovingPlatformPathCellType.Move;
        }

        public void MigrateLegacyPosition()
        {
            if (legacyPosition2D != Vector2Int.zero && position == Vector3.zero)
                position = new Vector3(legacyPosition2D.x, 0f, legacyPosition2D.y);

            legacyPosition2D = Vector2Int.zero;
        }
    }

    public MovingPlatformType platformType = MovingPlatformType.TriggeredOnce;
    [SerializeField, HideInInspector] private bool pauseOnSpawn;
    [SerializeField, HideInInspector] private float spawnPauseDuration = 0.5f;
    public bool useWaveController;
    public string waveId = "Wave";
    public bool useCustomWaveDelay;
    public float waveDelay;
    [FormerlySerializedAs("tileType")]
    [SerializeField, HideInInspector] private TileType legacyGroupTileType = TileType.Wood;
    [FormerlySerializedAs("moveSpeed")]
    [SerializeField, HideInInspector] private float legacyMoveSpeed = 1f;
    [FormerlySerializedAs("tileLocalCells")]
    [SerializeField, HideInInspector] private List<Vector2Int> legacyTileLocalCells = new List<Vector2Int> { Vector2Int.zero };
    [FormerlySerializedAs("pathCells")]
    [SerializeField, HideInInspector] private List<Vector2Int> legacyPathCells = new List<Vector2Int> { Vector2Int.zero };
    [InspectorName("Tile Local Cells")]
    public List<TileLocalCellData> tileCells = new List<TileLocalCellData>
    {
        new TileLocalCellData { position = Vector2Int.zero }
    };
    [InspectorName("Path Cells")]
    public List<PathCellData> pathCells = new List<PathCellData>
    {
        new PathCellData { position = Vector3.zero, moveSpeed = 10f }
    };

    public void MigrateLegacyData()
    {
        if ((tileCells == null || tileCells.Count == 0) && legacyTileLocalCells != null && legacyTileLocalCells.Count > 0)
        {
            tileCells = new List<TileLocalCellData>(legacyTileLocalCells.Count);
            for (int i = 0; i < legacyTileLocalCells.Count; i++)
            {
                tileCells.Add(new TileLocalCellData
                {
                    position = legacyTileLocalCells[i],
                    tileType = legacyGroupTileType == TileType.Ice ? TileType.Ice : TileType.Wood,
                    rotation = TileQuarterTurn.Deg0,
                    woodVariant = WoodTileVariant.Variant1
                });
            }
        }

        if (legacyTileLocalCells != null && legacyTileLocalCells.Count > 0)
            legacyTileLocalCells.Clear();

        if ((pathCells == null || pathCells.Count == 0) && legacyPathCells != null && legacyPathCells.Count > 0)
        {
            pathCells = new List<PathCellData>(legacyPathCells.Count);
            for (int i = 0; i < legacyPathCells.Count; i++)
            {
                pathCells.Add(new PathCellData
                {
                    position = new Vector3(legacyPathCells[i].x, 0f, legacyPathCells[i].y),
                    moveSpeed = Mathf.Max(0.01f, legacyMoveSpeed)
                });
            }
        }

        if (legacyPathCells != null && legacyPathCells.Count > 0)
            legacyPathCells.Clear();

        legacyGroupTileType = TileType.Wood;
        legacyMoveSpeed = Mathf.Max(0.01f, legacyMoveSpeed);
    }
}

[System.Serializable]
public class MovingPlatformWaveData
{
    public string waveId = "Wave";
    public float delayStep = 0.04f;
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
    [SerializeField] private List<MovingPlatformWaveData> movingPlatformWaves = new List<MovingPlatformWaveData>
    {
        new MovingPlatformWaveData()
    };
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
    public List<MovingPlatformWaveData> MovingPlatformWaves => movingPlatformWaves;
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

    public void SetTile(Vector2Int cell, TileType tileType, bool rotateY90 = false)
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
            tiles[i].rotateY90 = tileType == TileType.Wood && rotateY90;
            return;
        }

        if (tileType == TileType.Void)
            return;

        tiles.Add(new ChunkTileData
        {
            position = cell,
            type = tileType,
            rotateY90 = tileType == TileType.Wood && rotateY90
        });
    }

    public bool GetTileRotationY90(Vector2Int cell)
    {
        for (int i = 0; i < tiles.Count; i++)
        {
            if (tiles[i].position == cell)
                return tiles[i].rotateY90;
        }

        return false;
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

    public void ApplyBrush(Vector2Int cell, ChunkBrush brush, bool rotateWoodY90 = false)
    {
        if (!IsWithinBounds(cell))
            return;

        switch (brush)
        {
            case ChunkBrush.Floor:
                SetTile(cell, TileType.Floor);
                break;
            case ChunkBrush.Wood:
                SetTile(cell, TileType.Wood, rotateWoodY90);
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
                EntryCell = cell;
                break;
            case ChunkBrush.Exit:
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
        ValidateMovingPlatformWaves();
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

    private void ValidateMovingPlatformWaves()
    {
        if (movingPlatformWaves == null)
            movingPlatformWaves = new List<MovingPlatformWaveData>();

        if (movingPlatformWaves.Count == 0)
            movingPlatformWaves.Add(new MovingPlatformWaveData());

        for (int i = 0; i < movingPlatformWaves.Count; i++)
        {
            if (movingPlatformWaves[i] == null)
                movingPlatformWaves[i] = new MovingPlatformWaveData();

            if (string.IsNullOrWhiteSpace(movingPlatformWaves[i].waveId))
                movingPlatformWaves[i].waveId = "Wave";

            movingPlatformWaves[i].delayStep = Mathf.Max(0f, movingPlatformWaves[i].delayStep);
        }
    }

    private void ValidateMovingPlatforms()
    {
        for (int i = 0; i < movingPlatforms.Count; i++)
        {
            MovingPlatformChunkData movingPlatform = movingPlatforms[i];
            movingPlatform.MigrateLegacyData();

            if (movingPlatform.tileCells == null)
                movingPlatform.tileCells = new List<MovingPlatformChunkData.TileLocalCellData>();
            if (movingPlatform.pathCells == null)
                movingPlatform.pathCells = new List<MovingPlatformChunkData.PathCellData>();

            if (movingPlatform.tileCells.Count == 0)
            {
                movingPlatform.tileCells.Add(new MovingPlatformChunkData.TileLocalCellData
                {
                    position = Vector2Int.zero
                });
            }
            if (movingPlatform.pathCells.Count == 0)
            {
                movingPlatform.pathCells.Add(new MovingPlatformChunkData.PathCellData
                {
                    position = Vector3.zero,
                    moveSpeed = 10f
                });
            }

            List<MovingPlatformChunkData.PathCellData> normalizedPathCells = new List<MovingPlatformChunkData.PathCellData>(movingPlatform.pathCells.Count);
            for (int j = 0; j < movingPlatform.pathCells.Count; j++)
            {
                MovingPlatformChunkData.PathCellData pathCell = movingPlatform.pathCells[j];
                if (pathCell == null)
                    continue;

                if (pathCell.LegacyCellType == MovingPlatformPathCellType.Pause)
                {
                    if (normalizedPathCells.Count > 0)
                    {
                        MovingPlatformChunkData.PathCellData previousPathCell = normalizedPathCells[normalizedPathCells.Count - 1];
                        previousPathCell.pauseAfter = true;
                        previousPathCell.pauseDuration = Mathf.Max(0f, pathCell.pauseDuration);
                    }

                    continue;
                }

                pathCell.ClearLegacyCellType();
                normalizedPathCells.Add(pathCell);
            }

            if (normalizedPathCells.Count == 0)
            {
                normalizedPathCells.Add(new MovingPlatformChunkData.PathCellData
                {
                    position = Vector3.zero,
                    moveSpeed = 10f
                });
            }

            movingPlatform.pathCells = normalizedPathCells;

            for (int j = 0; j < movingPlatform.tileCells.Count; j++)
            {
                if (movingPlatform.tileCells[j] == null)
                {
                    movingPlatform.tileCells[j] = new MovingPlatformChunkData.TileLocalCellData();
                    continue;
                }

                movingPlatform.tileCells[j].MigrateLegacyData();

                if (movingPlatform.tileCells[j].tileType == TileType.Void || movingPlatform.tileCells[j].tileType == TileType.Floor || movingPlatform.tileCells[j].tileType == TileType.Fragile)
                    movingPlatform.tileCells[j].tileType = TileType.Wood;

                if (movingPlatform.tileCells[j].tileType != TileType.Wood)
                    movingPlatform.tileCells[j].woodVariant = WoodTileVariant.Variant1;
            }

            for (int j = 0; j < movingPlatform.pathCells.Count; j++)
            {
                if (movingPlatform.pathCells[j] == null)
                {
                    movingPlatform.pathCells[j] = new MovingPlatformChunkData.PathCellData();
                }

                movingPlatform.pathCells[j].MigrateLegacyPosition();
                Vector2Int clampedHorizontal = ClampToBounds(new Vector2Int(
                    Mathf.RoundToInt(movingPlatform.pathCells[j].position.x),
                    Mathf.RoundToInt(movingPlatform.pathCells[j].position.z)));
                movingPlatform.pathCells[j].position = new Vector3(
                    clampedHorizontal.x,
                    movingPlatform.pathCells[j].position.y,
                    clampedHorizontal.y);
                movingPlatform.pathCells[j].moveSpeed = Mathf.Max(0.01f, movingPlatform.pathCells[j].moveSpeed);
                movingPlatform.pathCells[j].pauseDuration = Mathf.Max(0f, movingPlatform.pathCells[j].pauseDuration);
            }
            movingPlatform.waveDelay = Mathf.Max(0f, movingPlatform.waveDelay);

            if (string.IsNullOrWhiteSpace(movingPlatform.waveId))
                movingPlatform.waveId = "Wave";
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
