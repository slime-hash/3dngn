using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class MovingPlatformGroup : MonoBehaviour
{
    private class WaveStep
    {
        public Vector3 startPosition;
        public Vector3 endPosition;
        public double moveDuration;
        public double pauseDuration;
    }

    private enum MotionState
    {
        Idle,
        Waiting,
        Moving,
        Completed
    }

    private class RuntimePathPoint
    {
        public Vector3 position;
        public float moveSpeed;
        public bool pauseAfter;
        public float pauseDuration;
    }

    [SerializeField] private MovingPlatformType platformType = MovingPlatformType.TriggeredOnce;
    [SerializeField] private List<Vector3> points = new List<Vector3>();
    [SerializeField] private MovingPlatformTile iceTileTemplate;
    [FormerlySerializedAs("woodTileTemplateDefault")]
    [SerializeField] private MovingPlatformTile woodTileTemplate1;
    [FormerlySerializedAs("woodTileTemplate90")]
    [SerializeField] private MovingPlatformTile woodTileTemplate2;
    [FormerlySerializedAs("woodTileTemplate270")]
    [SerializeField] private MovingPlatformTile woodTileTemplate3;

    private readonly List<MovingPlatformTile> spawnedTiles = new List<MovingPlatformTile>();
    private readonly Dictionary<Vector2Int, MovingPlatformTile> tilesByLocalCell = new Dictionary<Vector2Int, MovingPlatformTile>();
    private readonly List<RuntimePathPoint> runtimePathPoints = new List<RuntimePathPoint>();

    private float cellSize = 1f;
    private bool triggeredMoveStarted;
    private int passengerCount;
    private MotionState motionState = MotionState.Idle;
    private int currentPointIndex;
    private int targetPointIndex;
    private int autoLoopDirection = 1;
    private double waitUntilTime;
    private double moveStartTime;
    private double moveDuration;
    private Vector3 moveStartPosition;
    private Vector3 moveTargetPosition;
    private readonly List<WaveStep> waveSteps = new List<WaveStep>();
    private bool useWaveControllerMotion;
    private string waveKey;
    private float waveDelay;
    private float configuredWavePeriod;
    private double waveStartTime;
    private double waveInitialDelay;
    private double waveMotionDuration;
    private MovingPlatformWaveController waveController;
    private string registeredWaveKey;
    private string registeredWaveParticipantId;

    public MovingPlatformType PlatformType => platformType;

    public static float GetQuarterTurnDegrees(TileQuarterTurn rotation)
    {
        switch (rotation)
        {
            case TileQuarterTurn.Deg90:
                return 90f;
            case TileQuarterTurn.Deg180:
                return 180f;
            case TileQuarterTurn.Deg270:
                return 270f;
            default:
                return 0f;
        }
    }

    public void Initialize(RuntimeMovingPlatformSnapshot snapshot, float gridCellSize)
    {
        if (snapshot == null)
            return;

        platformType = snapshot.platformType;
        useWaveControllerMotion = snapshot.useWaveController && snapshot.platformType == MovingPlatformType.AutoLoop;
        waveKey = snapshot.waveKey;
        waveDelay = Mathf.Max(0f, snapshot.waveDelay);
        configuredWavePeriod = Mathf.Max(0f, snapshot.wavePeriod);
        cellSize = gridCellSize;
        passengerCount = 0;

        points.Clear();
        runtimePathPoints.Clear();
        for (int i = 0; i < snapshot.pathCells.Count; i++)
        {
            RuntimeMovingPlatformSnapshot.PathCellState pathCell = snapshot.pathCells[i];
            if (pathCell == null)
                continue;

            Vector3 point = pathCell.position * cellSize;
            points.Add(point);
            runtimePathPoints.Add(new RuntimePathPoint
            {
                position = point,
                moveSpeed = Mathf.Max(0.01f, pathCell.moveSpeed),
                pauseAfter = pathCell.pauseAfter,
                pauseDuration = Mathf.Max(0f, pathCell.pauseDuration)
            });
        }

        if (points.Count == 0)
        {
            points.Add(transform.position);
            runtimePathPoints.Add(new RuntimePathPoint
            {
                position = transform.position,
                moveSpeed = 10f,
                pauseAfter = false,
                pauseDuration = 0f
            });
        }

        transform.position = runtimePathPoints[0].position;
        triggeredMoveStarted = false;
        motionState = MotionState.Idle;
        currentPointIndex = 0;
        targetPointIndex = 0;
        autoLoopDirection = 1;
        waitUntilTime = 0d;
        moveStartTime = 0d;
        moveDuration = 0d;
        moveStartPosition = transform.position;
        moveTargetPosition = transform.position;
        waveSteps.Clear();
        waveInitialDelay = 0d;
        waveMotionDuration = 0d;
        BuildTiles(snapshot.tileLocalCells);

        UnregisterFromWaveController();

        if (useWaveControllerMotion && points.Count > 1)
        {
            waveInitialDelay = waveDelay;
            BuildWaveTimeline();
            waveController = MovingPlatformWaveController.GetOrCreate();
            if (waveController != null)
            {
                registeredWaveKey = waveKey;
                registeredWaveParticipantId = snapshot.id.ToString();
                waveStartTime = waveController.RegisterWave(
                    registeredWaveKey,
                    registeredWaveParticipantId,
                    waveInitialDelay + waveMotionDuration);
            }
            else
            {
                registeredWaveKey = null;
                registeredWaveParticipantId = null;
                waveStartTime = 0d;
            }
        }
        else if (platformType == MovingPlatformType.AutoLoop && points.Count > 1)
        {
            AdvanceFromCurrentPoint();
        }
    }

    public bool TryGetTileAtLocalCell(Vector2Int localCell, out MovingPlatformTile tile)
    {
        return tilesByLocalCell.TryGetValue(localCell, out tile);
    }

    public TileType GetTileTypeAtLocalCell(Vector2Int localCell)
    {
        return TryGetTileAtLocalCell(localCell, out MovingPlatformTile tile) ? tile.TileType : TileType.Void;
    }

    public Vector3 GetWorldPositionForLocalCell(Vector2Int localCell)
    {
        return transform.TransformPoint(new Vector3(localCell.x * cellSize, 0f, localCell.y * cellSize));
    }

    public void NotifyPassengerBoarded(MovingPlatformTile tile)
    {
        passengerCount++;

        if (platformType != MovingPlatformType.TriggeredOnce || triggeredMoveStarted || points.Count < 2)
            return;

        triggeredMoveStarted = true;
        motionState = MotionState.Idle;
        currentPointIndex = 0;
        targetPointIndex = 0;
        moveStartPosition = transform.position;
        moveTargetPosition = transform.position;
        AdvanceFromCurrentPoint();
    }

    public void NotifyPassengerLeft(MovingPlatformTile tile)
    {
        passengerCount = Mathf.Max(0, passengerCount - 1);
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

    private void BuildTiles(List<RuntimeMovingPlatformSnapshot.TileLocalCellState> tileLocalCells)
    {
        tilesByLocalCell.Clear();
        spawnedTiles.Clear();

        List<MovingPlatformTile> existingTiles = new List<MovingPlatformTile>(GetComponentsInChildren<MovingPlatformTile>(true));
        for (int i = 0; i < existingTiles.Count; i++)
        {
            if (Application.isPlaying)
                Destroy(existingTiles[i].gameObject);
            else
                DestroyImmediate(existingTiles[i].gameObject);
        }

        if (tileLocalCells == null || tileLocalCells.Count == 0)
        {
            tileLocalCells = new List<RuntimeMovingPlatformSnapshot.TileLocalCellState>
            {
                new RuntimeMovingPlatformSnapshot.TileLocalCellState
                {
                    position = Vector2Int.zero
                }
            };
        }

        for (int i = 0; i < tileLocalCells.Count; i++)
        {
            RuntimeMovingPlatformSnapshot.TileLocalCellState tileCell = tileLocalCells[i];
            if (tileCell == null)
                continue;

            MovingPlatformTile tileTemplate = ResolveTileTemplate(tileCell);
            if (tileTemplate == null)
                continue;

            MovingPlatformTile tile = Instantiate(tileTemplate, transform);
            tile.gameObject.SetActive(true);
            tile.Initialize(this, tileCell.position, cellSize, tileCell.tileType, tileCell.rotation, tileCell.woodVariant);

            tilesByLocalCell[tileCell.position] = tile;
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

    private MovingPlatformTile ResolveTileTemplate(RuntimeMovingPlatformSnapshot.TileLocalCellState tileCell)
    {
        MovingPlatformTile template = null;

        TileType cellTileType = tileCell != null ? tileCell.tileType : TileType.Wood;

        if (cellTileType == TileType.Ice)
        {
            template = iceTileTemplate;
        }
        else
        {
            WoodTileVariant variant = tileCell != null ? tileCell.woodVariant : WoodTileVariant.Variant1;
            switch (variant)
            {
                case WoodTileVariant.Variant2:
                    template = woodTileTemplate2 != null ? woodTileTemplate2 : woodTileTemplate1;
                    break;
                case WoodTileVariant.Variant3:
                    template = woodTileTemplate3 != null ? woodTileTemplate3 : woodTileTemplate1;
                    break;
                default:
                    template = woodTileTemplate1;
                    break;
            }
        }

        if (template == null)
            template = GetComponentInChildren<MovingPlatformTile>(true);

        if (iceTileTemplate != null && iceTileTemplate != template)
            iceTileTemplate.gameObject.SetActive(false);
        if (woodTileTemplate1 != null && woodTileTemplate1 != template)
            woodTileTemplate1.gameObject.SetActive(false);
        if (woodTileTemplate2 != null && woodTileTemplate2 != template)
            woodTileTemplate2.gameObject.SetActive(false);
        if (woodTileTemplate3 != null && woodTileTemplate3 != template)
            woodTileTemplate3.gameObject.SetActive(false);

        if (template == null)
            return null;

        template.gameObject.SetActive(true);
        return template;
    }

    private void Update()
    {
        if (useWaveControllerMotion)
        {
            UpdateWaveMotion(Time.timeAsDouble);
            return;
        }

        double now = Time.timeAsDouble;

        if (motionState == MotionState.Waiting)
        {
            if (now >= waitUntilTime)
                AdvanceFromCurrentPoint();

            return;
        }

        if (motionState != MotionState.Moving)
            return;

        if (moveDuration <= 0d)
        {
            CompleteMove();
            return;
        }

        float t = Mathf.Clamp01((float)((now - moveStartTime) / moveDuration));
        transform.position = Vector3.Lerp(moveStartPosition, moveTargetPosition, t);

        if (t >= 1f)
            CompleteMove();
    }

    private void AdvanceFromCurrentPoint()
    {
        motionState = MotionState.Idle;

        if (platformType == MovingPlatformType.TriggeredOnce)
        {
            if (currentPointIndex >= runtimePathPoints.Count - 1)
            {
                motionState = MotionState.Completed;
                return;
            }

            BeginMoveTo(currentPointIndex + 1);
            return;
        }

        if (runtimePathPoints.Count < 2)
        {
            motionState = MotionState.Completed;
            return;
        }

        int nextIndex = currentPointIndex + autoLoopDirection;
        if (nextIndex >= runtimePathPoints.Count || nextIndex < 0)
        {
            autoLoopDirection *= -1;
            nextIndex = currentPointIndex + autoLoopDirection;
        }

        if (nextIndex < 0 || nextIndex >= runtimePathPoints.Count || nextIndex == currentPointIndex)
        {
            motionState = MotionState.Completed;
            return;
        }

        BeginMoveTo(nextIndex);
    }

    private void BeginMoveTo(int nextPointIndex)
    {
        if (nextPointIndex < 0 || nextPointIndex >= runtimePathPoints.Count)
        {
            motionState = MotionState.Completed;
            return;
        }

        RuntimePathPoint targetPoint = runtimePathPoints[nextPointIndex];
        if (targetPoint == null)
        {
            motionState = MotionState.Completed;
            return;
        }

        targetPointIndex = nextPointIndex;
        moveStartPosition = transform.position;
        moveTargetPosition = targetPoint.position;

        float distance = Vector3.Distance(moveStartPosition, moveTargetPosition);
        float segmentSpeed = Mathf.Max(0.01f, targetPoint.moveSpeed);

        if (distance <= 0.0001f)
        {
            transform.position = moveTargetPosition;
            CompleteMove();
            return;
        }

        moveStartTime = Time.timeAsDouble;
        moveDuration = distance / segmentSpeed;
        motionState = MotionState.Moving;
    }

    private void CompleteMove()
    {
        transform.position = moveTargetPosition;
        currentPointIndex = targetPointIndex;

        RuntimePathPoint currentPoint = runtimePathPoints[currentPointIndex];
        if (currentPoint != null && currentPoint.pauseAfter && currentPoint.pauseDuration > 0f)
        {
            BeginWait(currentPoint.pauseDuration);
            return;
        }

        AdvanceFromCurrentPoint();
    }

    private void BeginWait(float duration)
    {
        waitUntilTime = Time.timeAsDouble + Mathf.Max(0f, duration);
        motionState = MotionState.Waiting;
    }

    private void BuildWaveTimeline()
    {
        waveSteps.Clear();
        waveMotionDuration = 0d;

        if (runtimePathPoints.Count < 2)
            return;

        for (int i = 1; i < runtimePathPoints.Count; i++)
        {
            RuntimePathPoint startPoint = runtimePathPoints[i - 1];
            RuntimePathPoint targetPoint = runtimePathPoints[i];
            if (startPoint == null || targetPoint == null)
                break;

            double moveStepDuration = Vector3.Distance(startPoint.position, targetPoint.position) /
                Mathf.Max(0.01f, targetPoint.moveSpeed);
            double pauseStepDuration = targetPoint.pauseAfter ? Mathf.Max(0f, targetPoint.pauseDuration) : 0d;

            waveSteps.Add(new WaveStep
            {
                startPosition = startPoint.position,
                endPosition = targetPoint.position,
                moveDuration = moveStepDuration,
                pauseDuration = pauseStepDuration
            });

            waveMotionDuration += moveStepDuration + pauseStepDuration;
        }
    }

    private void UpdateWaveMotion(double now)
    {
        if (runtimePathPoints.Count == 0)
            return;

        if (waveSteps.Count == 0 || waveMotionDuration <= 0d)
        {
            transform.position = runtimePathPoints[0].position;
            return;
        }

        double wavePeriod = configuredWavePeriod;

        if (wavePeriod <= 0d)
            wavePeriod = waveInitialDelay + waveMotionDuration;

        double waveElapsed = now - waveStartTime;
        if (waveElapsed <= 0d)
        {
            transform.position = runtimePathPoints[0].position;
            return;
        }

        double localTimeInWave = waveElapsed % wavePeriod;
        if (localTimeInWave < waveInitialDelay)
        {
            transform.position = runtimePathPoints[0].position;
            return;
        }

        double localTime = localTimeInWave - waveInitialDelay;
        if (localTime >= waveMotionDuration)
        {
            transform.position = runtimePathPoints[runtimePathPoints.Count - 1].position;
            return;
        }

        for (int i = 0; i < waveSteps.Count; i++)
        {
            WaveStep step = waveSteps[i];
            if (step == null)
                continue;

            if (step.moveDuration > 0d)
            {
                if (localTime <= step.moveDuration)
                {
                    float t = Mathf.Clamp01((float)(localTime / step.moveDuration));
                    transform.position = Vector3.Lerp(step.startPosition, step.endPosition, t);
                    return;
                }

                localTime -= step.moveDuration;
            }
            else
            {
                transform.position = step.endPosition;
            }

            if (step.pauseDuration > 0d)
            {
                if (localTime <= step.pauseDuration)
                {
                    transform.position = step.endPosition;
                    return;
                }

                localTime -= step.pauseDuration;
            }
        }

        transform.position = waveSteps[waveSteps.Count - 1].endPosition;
    }

    private void UnregisterFromWaveController()
    {
        if (waveController == null)
            return;

        waveController.UnregisterWave(registeredWaveKey, registeredWaveParticipantId);
        waveController = null;
        registeredWaveKey = null;
        registeredWaveParticipantId = null;
    }

    private void OnDestroy()
    {
        UnregisterFromWaveController();
    }
}
