using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public enum TileType
{
    Floor,
    Void,
    Ice,
    Fragile,
    Wood
}

public enum WorldObjectType
{
    None,
    IntactVase,
    CrackedVase,
    Wall
}

[System.Serializable]
public class TileEntry
{
    public Vector2Int position;
    public TileType type;
    public bool rotateY90;
}

[System.Serializable]
public class WorldObjectEntry
{
    public Vector2Int position;
    public WorldObjectType type;
    public GameObject prefab;
}

public class RuntimeChunkSnapshot
{
    public int id;
    public List<TileEntry> tiles = new List<TileEntry>();
    public List<WorldObjectEntry> objects = new List<WorldObjectEntry>();
    public List<RuntimeMovingPlatformSnapshot> movingPlatforms = new List<RuntimeMovingPlatformSnapshot>();
    public List<RuntimeRotatingTrapGroupSnapshot> rotatingTrapGroups = new List<RuntimeRotatingTrapGroupSnapshot>();
}

public class RuntimeMovingPlatformSnapshot
{
    public class PathCellState
    {
        public Vector3 position;
        public float moveSpeed;
        public bool pauseAfter;
        public float pauseDuration;
    }

    public class TileLocalCellState
    {
        public Vector2Int position;
        public TileType tileType;
        public TileQuarterTurn rotation;
        public WoodTileVariant woodVariant;
    }

    public int id;
    public MovingPlatformType platformType;
    public bool useWaveController;
    public string waveKey;
    public float waveDelay;
    public float wavePeriod;
    public List<TileLocalCellState> tileLocalCells = new List<TileLocalCellState>();
    public List<PathCellState> pathCells = new List<PathCellState>();
}

public class RuntimeRotatingTrapGroupSnapshot
{
    public int id;
    public string name;
    public GameObject prefab;
    public Vector3 pivotPosition;
    public float startAngle;
    public bool loop;
    public List<RuntimeRotatingTrapElementSnapshot> elements = new List<RuntimeRotatingTrapElementSnapshot>();
    public List<RuntimeRotatingTrapStepSnapshot> steps = new List<RuntimeRotatingTrapStepSnapshot>();
}

public class RuntimeRotatingTrapElementSnapshot
{
    public string name;
    public Vector3 localPosition;
}

public class RuntimeRotatingTrapStepSnapshot
{
    public TrapGroupActionType actionType;
    public float deltaAngle;
    public float duration;
    public Vector3 targetPosition;
}

public class LevelData : MonoBehaviour
{
    private class RuntimeTileState
    {
        public TileType type;
        public bool rotateY90;
    }

    private class RuntimeObjectState
    {
        public WorldObjectType type;
        public GameObject prefab;
    }

    private class PlacedChunk
    {
        public int id;
        public ChunkData chunk;
        public Vector2Int offset;
        public Vector2Int entryCell;
        public Vector2Int exitCell;
        public Vector2Int minCell;
        public Vector2Int maxCell;
        public Dictionary<Vector2Int, RuntimeTileState> tileStates = new Dictionary<Vector2Int, RuntimeTileState>();
        public Dictionary<Vector2Int, RuntimeObjectState> objectStates = new Dictionary<Vector2Int, RuntimeObjectState>();
        public List<RuntimeMovingPlatformSnapshot> movingPlatforms = new List<RuntimeMovingPlatformSnapshot>();
        public List<RuntimeRotatingTrapGroupSnapshot> rotatingTrapGroups = new List<RuntimeRotatingTrapGroupSnapshot>();
    }

    [Header("Chunk Runtime")]
    [SerializeField] private bool generateFromChunksOnAwake = true;
    [SerializeField] private string startChunkFolder = "Assets/projects/level/start";
    [SerializeField] private string chunkFolder = "Assets/projects/level";
    [SerializeField] private int runtimeChunkCount = 5;
    [SerializeField] private bool allowChunkRepeats = true;
    [SerializeField] private Vector2Int chunkJoinOffset = Vector2Int.up;
    [SerializeField] private List<ChunkData> startChunkLibrary = new List<ChunkData>();
    [SerializeField] private List<ChunkData> chunkLibrary = new List<ChunkData>();

    [Header("Generated Level")]
    public Vector2Int entryCell;
    public Vector2Int exitCell;
    public List<TileEntry> tiles = new List<TileEntry>();
    public List<WorldObjectEntry> objects = new List<WorldObjectEntry>();

    private readonly Dictionary<Vector2Int, VaseObstacle> runtimeVases = new Dictionary<Vector2Int, VaseObstacle>();
    private readonly Dictionary<Vector2Int, FragileTile> runtimeFragileTiles = new Dictionary<Vector2Int, FragileTile>();
    private readonly List<PlacedChunk> activeChunks = new List<PlacedChunk>();
    private readonly List<ChunkData> runtimeChunkPool = new List<ChunkData>();
    private int nextRuntimeChunkId = 1;
    private int nextMovingPlatformId = 1;
    private int nextRotatingTrapId = 1;

    public event Action<Vector2Int> TileRemoved;
    public event Action LayoutChanged;
    public event Action<int> ChunkRemoved;
    public event Action<RuntimeChunkSnapshot> ChunkAdded;

    public IReadOnlyList<ChunkData> ChunkLibrary => chunkLibrary;
    public IReadOnlyList<ChunkData> StartChunkLibrary => startChunkLibrary;

    private void Awake()
    {
#if UNITY_EDITOR
        if (chunkLibrary.Count == 0 && startChunkLibrary.Count == 0)
            RefreshChunkLibraryFromFolder();
#endif

        if (generateFromChunksOnAwake)
            GenerateRuntimeLevel();
    }

    public TileType GetTile(Vector2Int pos)
    {
        for (int i = 0; i < tiles.Count; i++)
            if (tiles[i].position == pos)
                return tiles[i].type;

        return TileType.Void;
    }

    public WorldObjectType GetObjectType(Vector2Int pos)
    {
        for (int i = 0; i < objects.Count; i++)
            if (objects[i].position == pos)
                return objects[i].type;

        return WorldObjectType.None;
    }

    public void RegisterVase(Vector2Int pos, VaseObstacle vase)
    {
        runtimeVases[pos] = vase;
    }

    public void UnregisterVaseRuntime(Vector2Int pos, VaseObstacle vase)
    {
        if (runtimeVases.TryGetValue(pos, out VaseObstacle currentVase) && currentVase == vase)
            runtimeVases.Remove(pos);
    }

    public void RemoveVase(Vector2Int pos)
    {
        RemoveObjectState(pos);
        runtimeVases.Remove(pos);
    }

    public void MarkVaseCracked(Vector2Int pos)
    {
        UpdateObjectState(pos, WorldObjectType.CrackedVase);
    }

    public bool TryGetVase(Vector2Int pos, out VaseObstacle vase)
    {
        return runtimeVases.TryGetValue(pos, out vase);
    }

    public void RegisterFragileTile(Vector2Int pos, FragileTile fragileTile)
    {
        runtimeFragileTiles[pos] = fragileTile;
    }

    public void UnregisterFragileTileRuntime(Vector2Int pos, FragileTile fragileTile)
    {
        if (runtimeFragileTiles.TryGetValue(pos, out FragileTile currentTile) && currentTile == fragileTile)
            runtimeFragileTiles.Remove(pos);
    }

    public void UnregisterFragileTile(Vector2Int pos, FragileTile fragileTile)
    {
        UnregisterFragileTileRuntime(pos, fragileTile);
    }

    public bool TryGetFragileTile(Vector2Int pos, out FragileTile fragileTile)
    {
        return runtimeFragileTiles.TryGetValue(pos, out fragileTile);
    }

    public void RemoveTile(Vector2Int pos)
    {
        UpdateTileState(pos, TileType.Void);
        RemoveObjectState(pos);
        TileRemoved?.Invoke(pos);
    }

    public void ClearRuntimeState()
    {
        runtimeVases.Clear();
        runtimeFragileTiles.Clear();
    }

    public void LoadFromChunk(ChunkData chunk)
    {
        if (chunk == null)
            return;

        ClearRuntimeState();
        activeChunks.Clear();
        runtimeChunkPool.Clear();
        nextRuntimeChunkId = 1;
        nextMovingPlatformId = 1;
        nextRotatingTrapId = 1;
        activeChunks.Add(CreatePlacedChunk(chunk, Vector2Int.zero));
        RebuildLevelFromActiveChunks(true, false);
    }

    [ContextMenu("Generate Runtime Level")]
    public void GenerateRuntimeLevel()
    {
        ClearRuntimeState();
        activeChunks.Clear();
        runtimeChunkPool.Clear();
        nextRuntimeChunkId = 1;
        nextMovingPlatformId = 1;
        nextRotatingTrapId = 1;
        RefillRuntimeChunkPool();

        int desiredCount = Mathf.Max(1, runtimeChunkCount);
        ChunkData startChunk = DrawStartChunk();
        if (startChunk == null)
            startChunk = DrawNextChunk();

        if (startChunk != null)
            AppendChunk(startChunk);

        for (int i = activeChunks.Count; i < desiredCount; i++)
        {
            if (!AppendNextRuntimeChunk())
                break;
        }

        RebuildLevelFromActiveChunks(true, true);
    }

    [ContextMenu("Reset Runtime Level")]
    public void ResetRuntimeLevel()
    {
        GenerateRuntimeLevel();
    }

    public void BuildFromChunks(IList<ChunkData> selectedChunks)
    {
        ClearRuntimeState();
        activeChunks.Clear();
        runtimeChunkPool.Clear();
        nextRuntimeChunkId = 1;
        nextMovingPlatformId = 1;
        nextRotatingTrapId = 1;

        if (selectedChunks == null || selectedChunks.Count == 0)
            return;

        bool hasPlacedChunk = false;
        Vector2Int previousExitCell = Vector2Int.zero;

        for (int i = 0; i < selectedChunks.Count; i++)
        {
            ChunkData chunk = selectedChunks[i];
            if (chunk == null)
                continue;

            Vector2Int offset = hasPlacedChunk
                ? previousExitCell + chunkJoinOffset - chunk.EntryCell
                : -chunk.EntryCell;

            Vector2Int chunkEntryCell = chunk.EntryCell + offset;
            Vector2Int chunkExitCell = chunk.ExitCell + offset;
            activeChunks.Add(CreatePlacedChunk(chunk, offset));

            if (!hasPlacedChunk)
            {
                entryCell = chunkEntryCell;
                hasPlacedChunk = true;
            }

            previousExitCell = chunkExitCell;
            exitCell = chunkExitCell;
        }

        RebuildLevelFromActiveChunks(true, true);
    }

    public bool AdvanceWindowIfNeeded(Vector2Int playerCell)
    {
        if (activeChunks.Count == 0)
            return false;

        bool changed = false;
        int currentChunkIndex = GetChunkIndexForCell(playerCell);
        List<int> removedChunkIds = new List<int>();
        List<RuntimeChunkSnapshot> addedChunkSnapshots = new List<RuntimeChunkSnapshot>();

        while (currentChunkIndex >= 2 && activeChunks.Count > 0)
        {
            removedChunkIds.Add(activeChunks[0].id);
            activeChunks.RemoveAt(0);
            changed = true;

            if (!AppendNextRuntimeChunk(out PlacedChunk newChunk))
                break;

            addedChunkSnapshots.Add(CreateSnapshot(newChunk));
            currentChunkIndex = GetChunkIndexForCell(playerCell);
        }

        if (changed)
        {
            RebuildLevelFromActiveChunks(false, false);

            for (int i = 0; i < removedChunkIds.Count; i++)
                ChunkRemoved?.Invoke(removedChunkIds[i]);

            for (int i = 0; i < addedChunkSnapshots.Count; i++)
                ChunkAdded?.Invoke(addedChunkSnapshots[i]);
        }

        return changed;
    }

    private void MergeChunk(
        ChunkData chunk,
        Vector2Int offset,
        Dictionary<Vector2Int, RuntimeTileState> tileMap,
        Dictionary<Vector2Int, RuntimeObjectState> objectMap)
    {
        for (int i = 0; i < chunk.Tiles.Count; i++)
        {
            ChunkTileData tile = chunk.Tiles[i];
            tileMap[tile.position + offset] = new RuntimeTileState
            {
                type = tile.type,
                rotateY90 = tile.rotateY90
            };
        }

        for (int i = 0; i < chunk.Objects.Count; i++)
        {
            ChunkObjectData obj = chunk.Objects[i];
            objectMap[obj.position + offset] = new RuntimeObjectState
            {
                type = obj.type,
                prefab = obj.prefab
            };
        }
    }

    private List<ChunkData> SelectChunksForRuntime()
    {
        List<ChunkData> availableChunks = new List<ChunkData>();
        for (int i = 0; i < chunkLibrary.Count; i++)
        {
            if (chunkLibrary[i] != null)
                availableChunks.Add(chunkLibrary[i]);
        }

        List<ChunkData> result = new List<ChunkData>();
        if (availableChunks.Count == 0)
            return result;

        int desiredCount = Mathf.Max(1, runtimeChunkCount);
        List<ChunkData> pool = new List<ChunkData>(availableChunks);

        while (result.Count < desiredCount)
        {
            if (pool.Count == 0)
            {
                if (!allowChunkRepeats)
                    break;

                pool.AddRange(availableChunks);
            }

            int index = UnityEngine.Random.Range(0, pool.Count);
            result.Add(pool[index]);
            pool.RemoveAt(index);
        }

        return result;
    }

    public List<RuntimeChunkSnapshot> GetActiveChunkSnapshots()
    {
        List<RuntimeChunkSnapshot> snapshots = new List<RuntimeChunkSnapshot>(activeChunks.Count);
        for (int i = 0; i < activeChunks.Count; i++)
            snapshots.Add(CreateSnapshot(activeChunks[i]));

        return snapshots;
    }

    private void RebuildLevelFromActiveChunks(bool clearRuntimeObjects, bool notifyLayoutChanged)
    {
        if (clearRuntimeObjects)
            ClearRuntimeState();

        tiles.Clear();
        objects.Clear();
        entryCell = Vector2Int.zero;
        exitCell = Vector2Int.zero;

        Dictionary<Vector2Int, RuntimeTileState> tileMap = new Dictionary<Vector2Int, RuntimeTileState>();
        Dictionary<Vector2Int, RuntimeObjectState> objectMap = new Dictionary<Vector2Int, RuntimeObjectState>();

        for (int i = 0; i < activeChunks.Count; i++)
        {
            PlacedChunk placedChunk = activeChunks[i];
            MergePlacedChunk(placedChunk, tileMap, objectMap);

            if (i == 0)
                entryCell = placedChunk.entryCell;

            exitCell = placedChunk.exitCell;
        }

        ApplyMaps(tileMap, objectMap);

        if (notifyLayoutChanged)
            LayoutChanged?.Invoke();
    }

    private void ApplyMaps(
        Dictionary<Vector2Int, RuntimeTileState> tileMap,
        Dictionary<Vector2Int, RuntimeObjectState> objectMap)
    {
        foreach (KeyValuePair<Vector2Int, RuntimeTileState> pair in tileMap)
        {
            tiles.Add(new TileEntry
            {
                position = pair.Key,
                type = pair.Value.type,
                rotateY90 = pair.Value.rotateY90
            });
        }

        foreach (KeyValuePair<Vector2Int, RuntimeObjectState> pair in objectMap)
        {
            objects.Add(new WorldObjectEntry
            {
                position = pair.Key,
                type = pair.Value.type,
                prefab = pair.Value.prefab
            });
        }
    }

    private bool AppendNextRuntimeChunk()
    {
        return AppendNextRuntimeChunk(out _);
    }

    private bool AppendNextRuntimeChunk(out PlacedChunk appendedChunk)
    {
        appendedChunk = null;
        ChunkData nextChunk = DrawNextChunk();
        if (nextChunk == null)
            return false;

        appendedChunk = AppendChunk(nextChunk);

        return true;
    }

    private PlacedChunk AppendChunk(ChunkData chunk)
    {
        Vector2Int offset = Vector2Int.zero;
        if (activeChunks.Count == 0)
            offset = -chunk.EntryCell;
        else
            offset = activeChunks[activeChunks.Count - 1].exitCell + chunkJoinOffset - chunk.EntryCell;

        PlacedChunk appendedChunk = CreatePlacedChunk(chunk, offset);
        activeChunks.Add(appendedChunk);
        return appendedChunk;
    }

    private ChunkData DrawNextChunk()
    {
        if (runtimeChunkPool.Count == 0)
        {
            if (!allowChunkRepeats && activeChunks.Count > 0)
                return null;

            RefillRuntimeChunkPool();
        }

        if (runtimeChunkPool.Count == 0)
            return null;

        int index = UnityEngine.Random.Range(0, runtimeChunkPool.Count);
        ChunkData chunk = runtimeChunkPool[index];
        runtimeChunkPool.RemoveAt(index);
        return chunk;
    }

    private ChunkData DrawStartChunk()
    {
        List<ChunkData> availableStartChunks = new List<ChunkData>();
        for (int i = 0; i < startChunkLibrary.Count; i++)
        {
            if (startChunkLibrary[i] != null)
                availableStartChunks.Add(startChunkLibrary[i]);
        }

        if (availableStartChunks.Count == 0)
            return null;

        int index = UnityEngine.Random.Range(0, availableStartChunks.Count);
        return availableStartChunks[index];
    }

    private void RefillRuntimeChunkPool()
    {
        runtimeChunkPool.Clear();

        for (int i = 0; i < chunkLibrary.Count; i++)
        {
            if (chunkLibrary[i] != null)
                runtimeChunkPool.Add(chunkLibrary[i]);
        }
    }

    private int GetChunkIndexForCell(Vector2Int cell)
    {
        for (int i = 0; i < activeChunks.Count; i++)
        {
            PlacedChunk placedChunk = activeChunks[i];
            if (cell.x < placedChunk.minCell.x || cell.x > placedChunk.maxCell.x)
                continue;

            if (cell.y < placedChunk.minCell.y || cell.y > placedChunk.maxCell.y)
                continue;

            return i;
        }

        return -1;
    }

    private PlacedChunk CreatePlacedChunk(ChunkData chunk, Vector2Int offset)
    {
        Dictionary<string, float> waveDelaySteps = BuildMovingPlatformWaveStepMap(chunk);
        Dictionary<MovingPlatformChunkData, float> resolvedWaveDelays = BuildResolvedWaveDelayMap(chunk, waveDelaySteps);
        Dictionary<string, float> resolvedWavePeriods = BuildResolvedWavePeriodMap(chunk, resolvedWaveDelays);

        PlacedChunk placedChunk = new PlacedChunk
        {
            id = nextRuntimeChunkId++,
            chunk = chunk,
            offset = offset,
            entryCell = chunk.EntryCell + offset,
            exitCell = chunk.ExitCell + offset,
            minCell = chunk.MinCell + offset,
            maxCell = chunk.MaxCell + offset
        };

        for (int i = 0; i < chunk.Tiles.Count; i++)
        {
            ChunkTileData tile = chunk.Tiles[i];
            placedChunk.tileStates[tile.position + offset] = new RuntimeTileState
            {
                type = tile.type,
                rotateY90 = tile.rotateY90
            };
        }

        for (int i = 0; i < chunk.Objects.Count; i++)
        {
            ChunkObjectData obj = chunk.Objects[i];
            placedChunk.objectStates[obj.position + offset] = new RuntimeObjectState
            {
                type = obj.type,
                prefab = obj.prefab
            };
        }

        for (int i = 0; i < chunk.MovingPlatforms.Count; i++)
        {
            MovingPlatformChunkData movingPlatform = chunk.MovingPlatforms[i];
            RuntimeMovingPlatformSnapshot snapshot = new RuntimeMovingPlatformSnapshot
            {
                id = nextMovingPlatformId++,
                platformType = movingPlatform.platformType,
                useWaveController = movingPlatform.useWaveController,
                waveKey = NormalizeWaveId(movingPlatform.waveId),
                waveDelay = resolvedWaveDelays.TryGetValue(movingPlatform, out float resolvedWaveDelay) ? resolvedWaveDelay : 0f,
                wavePeriod = resolvedWavePeriods.TryGetValue(NormalizeWaveId(movingPlatform.waveId), out float resolvedWavePeriod)
                    ? resolvedWavePeriod
                    : 0f
            };

            for (int j = 0; j < movingPlatform.tileCells.Count; j++)
            {
                MovingPlatformChunkData.TileLocalCellData tileCell = movingPlatform.tileCells[j];
                if (tileCell == null)
                    continue;

                snapshot.tileLocalCells.Add(new RuntimeMovingPlatformSnapshot.TileLocalCellState
                {
                    position = tileCell.position,
                    tileType = tileCell.tileType,
                    rotation = tileCell.rotation,
                    woodVariant = tileCell.woodVariant
                });
            }

            for (int j = 0; j < movingPlatform.pathCells.Count; j++)
            {
                MovingPlatformChunkData.PathCellData pathCell = movingPlatform.pathCells[j];
                if (pathCell == null)
                    continue;

                snapshot.pathCells.Add(new RuntimeMovingPlatformSnapshot.PathCellState
                {
                    position = new Vector3(
                        pathCell.position.x + offset.x,
                        pathCell.position.y,
                        pathCell.position.z + offset.y),
                    moveSpeed = pathCell.moveSpeed,
                    pauseAfter = pathCell.pauseAfter,
                    pauseDuration = pathCell.pauseDuration
                });
            }

            placedChunk.movingPlatforms.Add(snapshot);
        }

        for (int i = 0; i < chunk.RotatingTrapGroups.Count; i++)
        {
            RotatingTrapGroupChunkData trapGroup = chunk.RotatingTrapGroups[i];
            if (trapGroup == null)
                continue;

            RuntimeRotatingTrapGroupSnapshot snapshot = new RuntimeRotatingTrapGroupSnapshot
            {
                id = nextRotatingTrapId++,
                name = trapGroup.name,
                prefab = trapGroup.prefab,
                pivotPosition = new Vector3(
                    trapGroup.pivotPosition.x + offset.x,
                    trapGroup.pivotPosition.y,
                    trapGroup.pivotPosition.z + offset.y),
                startAngle = trapGroup.startAngle,
                loop = trapGroup.loop
            };

            for (int j = 0; j < trapGroup.elements.Count; j++)
            {
                RotatingTrapElementData element = trapGroup.elements[j];
                if (element == null)
                    continue;

                snapshot.elements.Add(new RuntimeRotatingTrapElementSnapshot
                {
                    name = element.name,
                    localPosition = element.localPosition
                });
            }

            for (int j = 0; j < trapGroup.steps.Count; j++)
            {
                RotatingTrapStepData step = trapGroup.steps[j];
                if (step == null)
                    continue;

                snapshot.steps.Add(new RuntimeRotatingTrapStepSnapshot
                {
                    actionType = step.actionType,
                    deltaAngle = step.deltaAngle,
                    duration = step.duration,
                    targetPosition = new Vector3(
                        step.targetPosition.x + offset.x,
                        step.targetPosition.y,
                        step.targetPosition.z + offset.y)
                });
            }

            placedChunk.rotatingTrapGroups.Add(snapshot);
        }

        return placedChunk;
    }

    private Dictionary<string, float> BuildMovingPlatformWaveStepMap(ChunkData chunk)
    {
        Dictionary<string, float> result = new Dictionary<string, float>();
        if (chunk == null)
            return result;

        List<MovingPlatformWaveData> waveSettings = chunk.MovingPlatformWaves;
        if (waveSettings == null)
            return result;

        for (int i = 0; i < waveSettings.Count; i++)
        {
            MovingPlatformWaveData waveSetting = waveSettings[i];
            if (waveSetting == null)
                continue;

            string normalizedWaveId = NormalizeWaveId(waveSetting.waveId);
            if (!result.ContainsKey(normalizedWaveId))
                result.Add(normalizedWaveId, Mathf.Max(0f, waveSetting.delayStep));
        }

        return result;
    }

    private float ResolveWaveDelay(
        MovingPlatformChunkData movingPlatform,
        Dictionary<string, float> waveDelaySteps,
        Dictionary<string, int> waveSequenceIndices)
    {
        if (movingPlatform == null || !movingPlatform.useWaveController)
            return 0f;

        if (movingPlatform.useCustomWaveDelay)
            return Mathf.Max(0f, movingPlatform.waveDelay);

        string normalizedWaveId = NormalizeWaveId(movingPlatform.waveId);
        float delayStep = waveDelaySteps.TryGetValue(normalizedWaveId, out float configuredStep)
            ? configuredStep
            : 0.04f;

        int sequenceIndex = waveSequenceIndices.TryGetValue(normalizedWaveId, out int currentIndex)
            ? currentIndex
            : 0;

        waveSequenceIndices[normalizedWaveId] = sequenceIndex + 1;
        return delayStep * sequenceIndex;
    }

    private Dictionary<MovingPlatformChunkData, float> BuildResolvedWaveDelayMap(
        ChunkData chunk,
        Dictionary<string, float> waveDelaySteps)
    {
        Dictionary<MovingPlatformChunkData, float> result = new Dictionary<MovingPlatformChunkData, float>();
        if (chunk == null)
            return result;

        Dictionary<string, int> waveSequenceIndices = new Dictionary<string, int>();
        List<MovingPlatformChunkData> movingPlatforms = chunk.MovingPlatforms;
        if (movingPlatforms == null)
            return result;

        for (int i = 0; i < movingPlatforms.Count; i++)
        {
            MovingPlatformChunkData movingPlatform = movingPlatforms[i];
            if (movingPlatform == null)
                continue;

            result[movingPlatform] = ResolveWaveDelay(movingPlatform, waveDelaySteps, waveSequenceIndices);
        }

        return result;
    }

    private Dictionary<string, float> BuildResolvedWavePeriodMap(
        ChunkData chunk,
        Dictionary<MovingPlatformChunkData, float> resolvedWaveDelays)
    {
        Dictionary<string, float> result = new Dictionary<string, float>();
        if (chunk == null)
            return result;

        List<MovingPlatformChunkData> movingPlatforms = chunk.MovingPlatforms;
        if (movingPlatforms == null)
            return result;

        for (int i = 0; i < movingPlatforms.Count; i++)
        {
            MovingPlatformChunkData movingPlatform = movingPlatforms[i];
            if (movingPlatform == null || !movingPlatform.useWaveController || movingPlatform.platformType != MovingPlatformType.AutoLoop)
                continue;

            string normalizedWaveId = NormalizeWaveId(movingPlatform.waveId);
            float waveDelay = resolvedWaveDelays.TryGetValue(movingPlatform, out float resolvedWaveDelay)
                ? resolvedWaveDelay
                : 0f;
            float totalDuration = waveDelay + CalculateWaveMotionDuration(movingPlatform);

            if (!result.TryGetValue(normalizedWaveId, out float currentPeriod) || totalDuration > currentPeriod)
                result[normalizedWaveId] = totalDuration;
        }

        return result;
    }

    private float CalculateWaveMotionDuration(MovingPlatformChunkData movingPlatform)
    {
        if (movingPlatform == null || movingPlatform.pathCells == null || movingPlatform.pathCells.Count < 2)
            return 0f;

        float duration = 0f;
        for (int i = 1; i < movingPlatform.pathCells.Count; i++)
        {
            MovingPlatformChunkData.PathCellData previousPathCell = movingPlatform.pathCells[i - 1];
            MovingPlatformChunkData.PathCellData currentPathCell = movingPlatform.pathCells[i];
            if (previousPathCell == null || currentPathCell == null)
                continue;

            float moveSpeed = Mathf.Max(0.01f, currentPathCell.moveSpeed);
            duration += Vector3.Distance(previousPathCell.position, currentPathCell.position) / moveSpeed;

            if (currentPathCell.pauseAfter)
                duration += Mathf.Max(0f, currentPathCell.pauseDuration);
        }

        return duration;
    }

    private string NormalizeWaveId(string waveId)
    {
        return string.IsNullOrWhiteSpace(waveId) ? "wave" : waveId.Trim().ToLowerInvariant();
    }

    private void MergePlacedChunk(
        PlacedChunk placedChunk,
        Dictionary<Vector2Int, RuntimeTileState> tileMap,
        Dictionary<Vector2Int, RuntimeObjectState> objectMap)
    {
        foreach (KeyValuePair<Vector2Int, RuntimeTileState> pair in placedChunk.tileStates)
        {
            if (pair.Value.type != TileType.Void)
            {
                tileMap[pair.Key] = new RuntimeTileState
                {
                    type = pair.Value.type,
                    rotateY90 = pair.Value.rotateY90
                };
            }
        }

        foreach (KeyValuePair<Vector2Int, RuntimeObjectState> pair in placedChunk.objectStates)
        {
            if (pair.Value.type != WorldObjectType.None)
                objectMap[pair.Key] = new RuntimeObjectState
                {
                    type = pair.Value.type,
                    prefab = pair.Value.prefab
                };
        }
    }

    private void UpdateTileState(Vector2Int pos, TileType tileType)
    {
        PlacedChunk placedChunk = FindPlacedChunk(pos);
        if (placedChunk != null)
        {
            if (tileType == TileType.Void)
                placedChunk.tileStates.Remove(pos);
            else
                placedChunk.tileStates[pos] = new RuntimeTileState
                {
                    type = tileType,
                    rotateY90 = false
                };
        }

        for (int i = tiles.Count - 1; i >= 0; i--)
        {
            if (tiles[i].position != pos)
                continue;

            if (tileType == TileType.Void)
                tiles.RemoveAt(i);
            else
            {
                tiles[i].type = tileType;
                tiles[i].rotateY90 = false;
            }

            return;
        }

        if (tileType != TileType.Void)
        {
            tiles.Add(new TileEntry
            {
                position = pos,
                type = tileType,
                rotateY90 = false
            });
        }
    }

    private void UpdateObjectState(Vector2Int pos, WorldObjectType objectType, GameObject prefab = null)
    {
        PlacedChunk placedChunk = FindPlacedChunk(pos);
        if (placedChunk != null)
        {
            if (objectType == WorldObjectType.None)
                placedChunk.objectStates.Remove(pos);
            else
                placedChunk.objectStates[pos] = new RuntimeObjectState
                {
                    type = objectType,
                    prefab = objectType == WorldObjectType.Wall ? prefab : null
                };
        }

        for (int i = objects.Count - 1; i >= 0; i--)
        {
            if (objects[i].position != pos)
                continue;

            if (objectType == WorldObjectType.None)
                objects.RemoveAt(i);
            else
            {
                objects[i].type = objectType;
                objects[i].prefab = objectType == WorldObjectType.Wall ? prefab : null;
            }

            return;
        }

        if (objectType != WorldObjectType.None)
        {
            objects.Add(new WorldObjectEntry
            {
                position = pos,
                type = objectType,
                prefab = objectType == WorldObjectType.Wall ? prefab : null
            });
        }
    }

    private void RemoveObjectState(Vector2Int pos)
    {
        UpdateObjectState(pos, WorldObjectType.None);
    }

    private RuntimeChunkSnapshot CreateSnapshot(PlacedChunk placedChunk)
    {
        RuntimeChunkSnapshot snapshot = new RuntimeChunkSnapshot
        {
            id = placedChunk.id
        };

        foreach (KeyValuePair<Vector2Int, RuntimeTileState> pair in placedChunk.tileStates)
        {
            if (pair.Value.type == TileType.Void)
                continue;

            snapshot.tiles.Add(new TileEntry
            {
                position = pair.Key,
                type = pair.Value.type,
                rotateY90 = pair.Value.rotateY90
            });
        }

        foreach (KeyValuePair<Vector2Int, RuntimeObjectState> pair in placedChunk.objectStates)
        {
            if (pair.Value.type == WorldObjectType.None)
                continue;

            snapshot.objects.Add(new WorldObjectEntry
            {
                position = pair.Key,
                type = pair.Value.type,
                prefab = pair.Value.prefab
            });
        }

        for (int i = 0; i < placedChunk.movingPlatforms.Count; i++)
        {
            RuntimeMovingPlatformSnapshot source = placedChunk.movingPlatforms[i];
            RuntimeMovingPlatformSnapshot movingPlatform = new RuntimeMovingPlatformSnapshot
            {
                id = source.id,
                platformType = source.platformType,
                useWaveController = source.useWaveController,
                waveKey = source.waveKey,
                waveDelay = source.waveDelay,
                wavePeriod = source.wavePeriod
            };

            for (int j = 0; j < source.tileLocalCells.Count; j++)
            {
                RuntimeMovingPlatformSnapshot.TileLocalCellState tileCell = source.tileLocalCells[j];
                if (tileCell == null)
                    continue;

                movingPlatform.tileLocalCells.Add(new RuntimeMovingPlatformSnapshot.TileLocalCellState
                {
                    position = tileCell.position,
                    tileType = tileCell.tileType,
                    rotation = tileCell.rotation,
                    woodVariant = tileCell.woodVariant
                });
            }

            for (int j = 0; j < source.pathCells.Count; j++)
            {
                RuntimeMovingPlatformSnapshot.PathCellState pathCell = source.pathCells[j];
                if (pathCell == null)
                    continue;

                movingPlatform.pathCells.Add(new RuntimeMovingPlatformSnapshot.PathCellState
                {
                    position = pathCell.position,
                    moveSpeed = pathCell.moveSpeed,
                    pauseAfter = pathCell.pauseAfter,
                    pauseDuration = pathCell.pauseDuration
                });
            }

            snapshot.movingPlatforms.Add(movingPlatform);
        }

        for (int i = 0; i < placedChunk.rotatingTrapGroups.Count; i++)
        {
            RuntimeRotatingTrapGroupSnapshot source = placedChunk.rotatingTrapGroups[i];
            RuntimeRotatingTrapGroupSnapshot trapGroup = new RuntimeRotatingTrapGroupSnapshot
            {
                id = source.id,
                name = source.name,
                prefab = source.prefab,
                pivotPosition = source.pivotPosition,
                startAngle = source.startAngle,
                loop = source.loop
            };

            for (int j = 0; j < source.elements.Count; j++)
            {
                RuntimeRotatingTrapElementSnapshot element = source.elements[j];
                trapGroup.elements.Add(new RuntimeRotatingTrapElementSnapshot
                {
                    name = element.name,
                    localPosition = element.localPosition
                });
            }

            for (int j = 0; j < source.steps.Count; j++)
            {
                RuntimeRotatingTrapStepSnapshot step = source.steps[j];
                trapGroup.steps.Add(new RuntimeRotatingTrapStepSnapshot
                {
                    actionType = step.actionType,
                    deltaAngle = step.deltaAngle,
                    duration = step.duration,
                    targetPosition = step.targetPosition
                });
            }

            snapshot.rotatingTrapGroups.Add(trapGroup);
        }

        return snapshot;
    }

    private PlacedChunk FindPlacedChunk(Vector2Int cell)
    {
        int chunkIndex = GetChunkIndexForCell(cell);
        if (chunkIndex < 0 || chunkIndex >= activeChunks.Count)
            return null;

        return activeChunks[chunkIndex];
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        RefreshChunkLibraryFromFolder();
        runtimeChunkCount = Mathf.Max(1, runtimeChunkCount);
    }

    [ContextMenu("Refresh Chunk Library")]
    private void RefreshChunkLibraryFromFolder()
    {
        startChunkLibrary = LoadChunksFromFolder(startChunkFolder);
        chunkLibrary = LoadChunksFromFolder(chunkFolder, startChunkFolder);
    }

    private List<ChunkData> LoadChunksFromFolder(string folder, params string[] excludedFolders)
    {
        List<ChunkData> refreshedLibrary = new List<ChunkData>();

        if (string.IsNullOrWhiteSpace(folder) || !AssetDatabase.IsValidFolder(folder))
            return refreshedLibrary;

        string[] guids = AssetDatabase.FindAssets("t:ChunkData", new[] { folder });

        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);

            bool isExcluded = false;
            for (int j = 0; j < excludedFolders.Length; j++)
            {
                string excludedFolder = excludedFolders[j];
                if (!string.IsNullOrWhiteSpace(excludedFolder) &&
                    path.StartsWith(excludedFolder + "/", StringComparison.OrdinalIgnoreCase))
                {
                    isExcluded = true;
                    break;
                }
            }

            if (isExcluded)
                continue;

            ChunkData chunk = AssetDatabase.LoadAssetAtPath<ChunkData>(path);
            if (chunk != null)
                refreshedLibrary.Add(chunk);
        }

        refreshedLibrary.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return refreshedLibrary;
    }
#endif
}
