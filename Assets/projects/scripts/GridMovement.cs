using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class GridMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridPosition gridPosition;
    [SerializeField] private LevelData levelData;
    [SerializeField] private Transform spawnPoint;

    [Header("Settings")]
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private float moveDuration = 0.15f;
    [SerializeField] private float jumpHeight = 0.5f;
    [SerializeField] private float iceSlideDuration = 0.12f;
    [SerializeField] private float voidHoverHeight = 1f;
    [SerializeField] private float voidHoverDuration = 0.15f;
    [SerializeField] private float voidFallDuration = 0.5f;
    [SerializeField] private float voidFallDistance = 5f;
    [SerializeField] private float fallRotateSpeed = 720f;
    [SerializeField] private float collapseFallDelay = 0.05f;
    [SerializeField] private bool useLevelEntryAsSpawn = true;
    [SerializeField] private bool regenerateLevelOnDeath = true;
    [SerializeField] private float movingPlatformRideHeight = 0.5f;
	[SerializeField] private float vaseStopOffset = 0.5f;

    [Header("Hold Move")]
    [SerializeField] private float firstRepeatDelay = 0.25f;
    [SerializeField] private float repeatDelay = 0.10f;

    private PlayerInputActions input;
    private bool isMoving;
    private bool isFalling;
    private bool isTrapDying;
    private MovingPlatformGroup currentPlatformGroup;
    private Vector2Int currentPlatformLocalCell;

    private Vector2Int heldDirection = Vector2Int.zero;
    private bool isHoldingMove;
    private float nextRepeatTime;
    private readonly Collider[] queryHits = new Collider[32];

    private void Awake()
    {
        input = new PlayerInputActions();
    }

    private void Start()
    {
        AlignSpawnToLevelEntry();
    }

    private void Update()
    {
        if (isMoving)
            return;

        if (isHoldingMove && heldDirection != Vector2Int.zero && Time.time >= nextRepeatTime)
        {
            TryMove(heldDirection);
            nextRepeatTime = Time.time + repeatDelay;
        }
    }

    private void LateUpdate()
    {
        if (currentPlatformGroup != null)
        {
            gridPosition.Cell = WorldToCell(transform.position);

            if (!isMoving && !isFalling && levelData != null)
                levelData.AdvanceWindowIfNeeded(gridPosition.Cell);
        }
    }

    private void OnEnable()
    {
        input.Enable();
        input.Gameplay.Move.performed += OnMovePerformed;
        input.Gameplay.Move.canceled += OnMoveCanceled;

        if (levelData != null)
            levelData.TileRemoved += OnTileRemoved;
    }

    private void OnDisable()
    {
        input.Gameplay.Move.performed -= OnMovePerformed;
        input.Gameplay.Move.canceled -= OnMoveCanceled;

        if (levelData != null)
            levelData.TileRemoved -= OnTileRemoved;

        input.Disable();
    }

    private void OnMovePerformed(InputAction.CallbackContext context)
    {
        Vector2 moveInput = context.ReadValue<Vector2>();
        Vector2Int direction = Vector2Int.zero;

        if (moveInput.y > 0.5f) direction = Vector2Int.up;
        else if (moveInput.y < -0.5f) direction = Vector2Int.down;
        else if (moveInput.x < -0.5f) direction = Vector2Int.left;
        else if (moveInput.x > 0.5f) direction = Vector2Int.right;

        if (direction == Vector2Int.zero)
            return;

        heldDirection = direction;
        isHoldingMove = true;
        nextRepeatTime = Time.time + firstRepeatDelay;

        if (!isMoving)
            TryMove(direction);
    }

    private void OnMoveCanceled(InputAction.CallbackContext context)
    {
        heldDirection = Vector2Int.zero;
        isHoldingMove = false;
    }

    private void TryMove(Vector2Int direction)
    {
        FaceDirection(direction);

        if (currentPlatformGroup != null)
        {
            TryMoveOnMovingPlatform(direction);
            return;
        }

        Vector2Int targetCell = gridPosition.Cell + direction;
        TryMoveToWorldCell(targetCell, direction, transform.position);
    }

    private IEnumerator JumpRoutine(Vector3 start, Vector3 end, Action onComplete = null)
    {
        isMoving = true;
        yield return MoveArc(start, end, moveDuration, jumpHeight);
        transform.position = end;
        onComplete?.Invoke();
        HandleLandedOnCurrentCell();
        isMoving = false;
    }

    private IEnumerator VaseBounceRoutine(Vector3 start, Vector3 end, Vector2Int direction, VaseObstacle vase)
    {
        isMoving = true;

        yield return MoveArc(start, end, moveDuration * 0.5f, jumpHeight * 0.7f);
        vase.Crack(direction);
        yield return MoveArc(end, start, moveDuration * 0.5f, jumpHeight * 0.4f);

        transform.position = start;
        isMoving = false;
    }

    private IEnumerator ObstacleBounceRoutine(Vector3 start, Vector3 end)
    {
        isMoving = true;
        yield return MoveArc(start, end, moveDuration * 0.45f, jumpHeight * 0.55f);
        yield return MoveArc(end, start, moveDuration * 0.45f, jumpHeight * 0.35f);
        transform.position = start;
        isMoving = false;
    }

    private IEnumerator JumpToMovingPlatformRoutine(Vector3 start, MovingPlatformTile tile, Vector2Int direction)
    {
        isMoving = true;
        yield return MoveArcDynamic(
            start,
            () => tile != null ? tile.transform.position : start,
            moveDuration,
            jumpHeight);

        if (tile != null)
        {
            transform.position = tile.transform.position;
            AttachToMovingPlatform(tile);

            if (tile.IsIce)
            {
                yield return IceSlideOnMovingPlatformRoutine(direction);
                isMoving = false;
                yield break;
            }
        }

        HandleLandedOnCurrentCell();
        isMoving = false;
    }

    private IEnumerator MoveOnMovingPlatformRoutine(Vector3 start, Vector2Int localTargetCell)
    {
        isMoving = true;
        Vector3 fallbackEnd = currentPlatformGroup != null
            ? currentPlatformGroup.GetWorldPositionForLocalCell(localTargetCell)
            : start;

        yield return MoveArcDynamic(
            start,
            () => currentPlatformGroup != null
                ? currentPlatformGroup.GetWorldPositionForLocalCell(localTargetCell)
                : fallbackEnd,
            moveDuration,
            jumpHeight);

        currentPlatformLocalCell = localTargetCell;
        if (currentPlatformGroup != null)
            transform.position = currentPlatformGroup.GetWorldPositionForLocalCell(localTargetCell);

        HandleLandedOnCurrentCell();
        isMoving = false;
    }

    private IEnumerator MoveArc(Vector3 start, Vector3 end, float duration, float height)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            Vector3 currentPosition = Vector3.Lerp(start, end, t);
            float arc = Mathf.Sin(t * Mathf.PI) * height;
            currentPosition.y += arc;

            transform.position = currentPosition;
            yield return null;
        }
    }

    private IEnumerator MoveArcDynamic(Vector3 start, Func<Vector3> endProvider, float duration, float height)
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            Vector3 end = endProvider();
            Vector3 currentPosition = Vector3.Lerp(start, end, t);
            float arc = Mathf.Sin(t * Mathf.PI) * height;
            currentPosition.y += arc;

            transform.position = currentPosition;
            yield return null;
        }
    }

    private IEnumerator IceSlideRoutine(Vector2Int direction, Vector2Int firstTargetCell)
    {
        isMoving = true;
        yield return IceSlideWorldRoutine(direction, firstTargetCell, transform.position);
        isMoving = false;
    }

    private IEnumerator IceSlideWorldRoutine(Vector2Int direction, Vector2Int firstTargetCell, Vector3 startPosition)
    {
        Vector2Int currentCell = gridPosition.Cell;
        Vector2Int nextCell = firstTargetCell;
        Vector3 currentPosition = startPosition;

        while (true)
        {
            WorldObjectType nextObjectType = levelData != null ? levelData.GetObjectType(nextCell) : WorldObjectType.None;

            if (nextObjectType == WorldObjectType.Wall)
            {
                Vector3 nextPosition = CellToWorld(nextCell, transform.position.y);
                yield return IceObstacleBounceRoutine(currentPosition, nextPosition);
                break;
            }

            if (levelData != null && levelData.TryGetVase(nextCell, out VaseObstacle vase))
            {
                Vector3 slideDir = new Vector3(direction.x, 0f, direction.y);
				Vector3 nextPosition = CellToWorld(nextCell, transform.position.y) - slideDir * vaseStopOffset;

                if (vase.IsCracked)
                {
                    yield return SlideRoutineInternal(currentPosition, nextPosition, iceSlideDuration);
                    currentPosition = nextPosition;
                    gridPosition.Cell = nextCell;
                    vase.Consume();

                    currentCell = nextCell;
                    nextCell = currentCell + direction;
                    continue;
                }

				yield return IceVaseBounceRoutine(currentPosition, nextPosition, direction, vase);
				break;
            }

            TileType nextTile = levelData != null ? levelData.GetTile(nextCell) : TileType.Void;
            Vector3 targetPosition = CellToWorld(nextCell, transform.position.y);

            if (TryGetMovingPlatformAtWorldPosition(targetPosition, out MovingPlatformTile movingPlatformTile))
            {
                yield return SlideRoutineDynamicInternal(
                    currentPosition,
                    () => movingPlatformTile != null ? movingPlatformTile.transform.position : currentPosition,
                    iceSlideDuration);

                if (movingPlatformTile != null)
                {
                    transform.position = movingPlatformTile.transform.position;
                    AttachToMovingPlatform(movingPlatformTile);

                    if (movingPlatformTile.IsIce)
                        yield return IceSlideOnMovingPlatformRoutine(direction);
                    else
                        HandleLandedOnCurrentCell();
                }

                break;
            }

            if (nextTile == TileType.Ice)
            {
                yield return SlideRoutineInternal(currentPosition, targetPosition, iceSlideDuration);
                currentPosition = targetPosition;
                gridPosition.Cell = nextCell;
                currentCell = nextCell;
                nextCell = currentCell + direction;
                continue;
            }

            if (nextTile == TileType.Floor || nextTile == TileType.Fragile || nextTile == TileType.Wood)
            {
                yield return SlideRoutineInternal(currentPosition, targetPosition, iceSlideDuration);
                gridPosition.Cell = nextCell;
                HandleLandedOnCurrentCell();
                break;
            }

            gridPosition.Cell = nextCell;
            yield return IceVoidMoveRoutineInternal(currentPosition, targetPosition);
            break;
        }

    }

	private IEnumerator IceVaseBounceRoutine(Vector3 start, Vector3 end, Vector2Int direction, VaseObstacle vase)
{
    isMoving = true;

    yield return SlideRoutineInternal(start, end, iceSlideDuration);
    vase.Crack(direction);
    yield return SlideRoutineInternal(end, start, iceSlideDuration);

    transform.position = start;
    isMoving = false;
}

    private IEnumerator IceObstacleBounceRoutine(Vector3 start, Vector3 end)
    {
        isMoving = true;
        yield return SlideRoutineInternal(start, end, iceSlideDuration);
        yield return SlideRoutineInternal(end, start, iceSlideDuration);
        transform.position = start;
        isMoving = false;
    }

    // private IEnumerator SlideRoutineInternal(Vector3 start, Vector3 end, float duration)
    // {
    //     float elapsed = 0f;

    //     while (elapsed < duration)
    //     {
    //         elapsed += Time.deltaTime;
    //         float t = elapsed / duration;
    //         transform.position = Vector3.Lerp(start, end, t);
    //         yield return null;
    //     }

    //     transform.position = end;
    // }

    private IEnumerator SlideRoutineInternal(Vector3 start, Vector3 end, float duration)
{
    float elapsed = 0f;
    float fixedY = start.y;

    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        Vector3 pos = Vector3.Lerp(start, end, t);
        pos.y = fixedY;
        transform.position = pos;

        yield return null;
    }

    transform.position = new Vector3(end.x, fixedY, end.z);
}

    // private IEnumerator SlideRoutineDynamicInternal(Vector3 start, Func<Vector3> endProvider, float duration)
    // {
    //     float elapsed = 0f;

    //     while (elapsed < duration)
    //     {
    //         elapsed += Time.deltaTime;
    //         float t = elapsed / duration;
    //         transform.position = Vector3.Lerp(start, endProvider(), t);
    //         yield return null;
    //     }

    //     transform.position = endProvider();
    // }

private IEnumerator SlideRoutineDynamicInternal(Vector3 start, Func<Vector3> endProvider, float duration)
{
    float elapsed = 0f;
    float fixedY = start.y;

    while (elapsed < duration)
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        Vector3 end = endProvider();
        Vector3 pos = Vector3.Lerp(start, end, t);
        pos.y = fixedY;
        transform.position = pos;

        yield return null;
    }

    Vector3 finalPos = endProvider();
    finalPos.y = fixedY;
    transform.position = finalPos;
}

    private IEnumerator SlideOnMovingPlatformLocalRoutine(Vector2Int startLocalCell, Vector2Int endLocalCell)
    {
        float elapsed = 0f;
        Vector3 startLocal = new Vector3(startLocalCell.x * cellSize, movingPlatformRideHeight, startLocalCell.y * cellSize);
        Vector3 endLocal = new Vector3(endLocalCell.x * cellSize, movingPlatformRideHeight, endLocalCell.y * cellSize);

        while (elapsed < iceSlideDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / iceSlideDuration;
            transform.localPosition = Vector3.Lerp(startLocal, endLocal, t);
            yield return null;
        }

        transform.localPosition = endLocal;
    }

    private IEnumerator IceSlideOnMovingPlatformRoutine(Vector2Int direction)
    {
        while (currentPlatformGroup != null)
        {
            Vector2Int localTargetCell = currentPlatformLocalCell + direction;
            if (currentPlatformGroup.TryGetTileAtLocalCell(localTargetCell, out MovingPlatformTile platformTile))
            {
                Vector2Int localStartCell = currentPlatformLocalCell;
                yield return SlideOnMovingPlatformLocalRoutine(localStartCell, platformTile.LocalCell);
                currentPlatformLocalCell = platformTile.LocalCell;
                gridPosition.Cell = WorldToCell(transform.position);

                if (platformTile.IsIce)
                    continue;

                yield break;
            }

            Vector3 worldStart = transform.position;
            Vector2Int worldTargetCell = WorldToCell(currentPlatformGroup.GetWorldPositionForLocalCell(localTargetCell));
            DetachFromMovingPlatform();
            gridPosition.Cell = WorldToCell(worldStart);
            yield return IceSlideWorldRoutine(direction, worldTargetCell, worldStart);
            yield break;
        }
    }

    private IEnumerator VoidMoveRoutine(Vector3 start, Vector3 target)
    {
        isMoving = true;
        isFalling = true;
        yield return VoidMoveRoutineInternal(start, target);
        isMoving = false;
        isFalling = false;
    }

    private IEnumerator VoidMoveRoutineInternal(Vector3 start, Vector3 target)
    {
        Vector3 hoverPoint = new Vector3(target.x, target.y + voidHoverHeight, target.z);

        float elapsed = 0f;

        while (elapsed < voidHoverDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / voidHoverDuration;
            transform.position = Vector3.Lerp(start, hoverPoint, t);
            yield return null;
        }

        transform.position = hoverPoint;

        yield return new WaitForSeconds(0.1f);

        Vector3 fallEnd = hoverPoint + Vector3.down * voidFallDistance;

        elapsed = 0f;

        while (elapsed < voidFallDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / voidFallDuration;
            transform.position = Vector3.Lerp(hoverPoint, fallEnd, t);
            transform.Rotate(0f, fallRotateSpeed * Time.deltaTime, 0f);
            yield return null;
        }

        transform.position = fallEnd;

        yield return new WaitForSeconds(0.5f);

        Respawn();
    }

    private IEnumerator IceVoidMoveRoutineInternal(Vector3 start, Vector3 target)
    {
        float elapsed = 0f;
        float fixedY = start.y;

        while (elapsed < iceSlideDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / iceSlideDuration);

            Vector3 position = Vector3.Lerp(start, target, t);
            position.y = fixedY;
            transform.position = position;
            yield return null;
        }

        Vector3 edgePoint = new Vector3(target.x, fixedY, target.z);
        transform.position = edgePoint;

        yield return new WaitForSeconds(0.1f);

        Vector3 fallEnd = edgePoint + Vector3.down * voidFallDistance;
        elapsed = 0f;

        while (elapsed < voidFallDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / voidFallDuration;
            transform.position = Vector3.Lerp(edgePoint, fallEnd, t);
            transform.Rotate(0f, fallRotateSpeed * Time.deltaTime, 0f);
            yield return null;
        }

        transform.position = fallEnd;

        yield return new WaitForSeconds(0.5f);

        Respawn();
    }

    private IEnumerator CollapseFallRoutine(Vector3 start)
    {
        isMoving = true;
        isFalling = true;

        yield return new WaitForSeconds(collapseFallDelay);

        Vector3 fallEnd = start + Vector3.down * voidFallDistance;
        float elapsed = 0f;

        while (elapsed < voidFallDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / voidFallDuration;
            transform.position = Vector3.Lerp(start, fallEnd, t);
            transform.Rotate(0f, fallRotateSpeed * Time.deltaTime, 0f);
            yield return null;
        }

        transform.position = fallEnd;

        yield return new WaitForSeconds(0.5f);

        Respawn();
        isMoving = false;
        isFalling = false;
    }

    private IEnumerator TrapDeathRoutine()
    {
        isTrapDying = true;
        isMoving = true;
        isFalling = true;
        DetachFromMovingPlatform();

        Vector3 start = transform.position;
        Vector3 fallEnd = start + Vector3.down * (voidFallDistance * 0.75f);
        float elapsed = 0f;

        while (elapsed < voidFallDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / voidFallDuration);
            transform.position = Vector3.Lerp(start, fallEnd, t);
            transform.Rotate(0f, fallRotateSpeed * Time.deltaTime, 0f);
            yield return null;
        }

        transform.position = fallEnd;
        yield return new WaitForSeconds(0.35f);

        Respawn();
        isTrapDying = false;
        isMoving = false;
        isFalling = false;
    }

    private void HandleLandedOnCurrentCell()
    {
        if (levelData == null || isFalling)
            return;

        gridPosition.Cell = WorldToCell(transform.position);

        if (TryAttachToMovingPlatformAtCurrentPosition())
        {
            levelData.AdvanceWindowIfNeeded(gridPosition.Cell);
            return;
        }

        DetachFromMovingPlatform();
        levelData.AdvanceWindowIfNeeded(gridPosition.Cell);

        TileType currentTile = levelData.GetTile(gridPosition.Cell);

        if (currentTile == TileType.Void)
        {
            StartCoroutine(CollapseFallRoutine(transform.position));
            return;
        }

        if (currentTile == TileType.Fragile && levelData.TryGetFragileTile(gridPosition.Cell, out FragileTile fragileTile))
            fragileTile.OnPlayerStepped();
    }

    private void OnTileRemoved(Vector2Int cell)
    {
        if (isFalling || isMoving || gridPosition.Cell != cell)
            return;

        StartCoroutine(CollapseFallRoutine(transform.position));
    }

    private void Respawn()
    {
        DetachFromMovingPlatform();
        isTrapDying = false;

        if (regenerateLevelOnDeath && levelData != null)
            levelData.ResetRuntimeLevel();

        AlignSpawnToLevelEntry();
        transform.position = spawnPoint.position;
        gridPosition.Cell = levelData != null ? levelData.entryCell : Vector2Int.zero;
        transform.rotation = Quaternion.identity;
        HandleLandedOnCurrentCell();
    }

    private Vector3 CellToWorld(Vector2Int cell, float y)
    {
        return new Vector3(cell.x * cellSize, y, cell.y * cellSize);
    }

    private Vector2Int WorldToCell(Vector3 worldPosition)
    {
        return new Vector2Int(
            Mathf.RoundToInt(worldPosition.x / cellSize),
            Mathf.RoundToInt(worldPosition.z / cellSize));
    }

    private void AlignSpawnToLevelEntry()
    {
        if (!useLevelEntryAsSpawn || levelData == null || spawnPoint == null)
            return;

        Vector3 entryWorld = CellToWorld(levelData.entryCell, spawnPoint.position.y);
        spawnPoint.position = entryWorld;
        transform.position = entryWorld;
        gridPosition.Cell = levelData.entryCell;
    }

    private void TryMoveToWorldCell(Vector2Int targetCell, Vector2Int direction, Vector3 startPosition)
    {
        Vector3 targetPosition = CellToWorld(targetCell, transform.position.y);
        var currentTile = levelData != null ? levelData.GetTile(gridPosition.Cell) : TileType.Void;
        var targetTile = levelData != null ? levelData.GetTile(targetCell) : TileType.Void;
        var targetObjectType = levelData != null ? levelData.GetObjectType(targetCell) : WorldObjectType.None;

        if (TryGetMovingPlatformAtWorldPosition(targetPosition, out MovingPlatformTile movingPlatformTile))
        {
            if (currentTile == TileType.Ice || movingPlatformTile.IsIce)
                StartCoroutine(IceSlideRoutine(direction, targetCell));
            else
                StartCoroutine(JumpToMovingPlatformRoutine(startPosition, movingPlatformTile, direction));
            return;
        }

        if (currentTile == TileType.Ice || targetTile == TileType.Ice)
        {
            StartCoroutine(IceSlideRoutine(direction, targetCell));
            return;
        }

        if (targetObjectType == WorldObjectType.Wall)
        {
            StartCoroutine(ObstacleBounceRoutine(startPosition, targetPosition));
            return;
        }

        if (levelData != null && levelData.TryGetVase(targetCell, out VaseObstacle vase))
        {
            if (vase.IsCracked)
            {
                gridPosition.Cell = targetCell;
                StartCoroutine(JumpRoutine(startPosition, targetPosition, () => vase.Consume()));
            }
            else
            {
                StartCoroutine(VaseBounceRoutine(startPosition, targetPosition, direction, vase));
            }

            return;
        }

        gridPosition.Cell = targetCell;

        if (targetTile == TileType.Void)
            StartCoroutine(VoidMoveRoutine(startPosition, targetPosition));
        else
            StartCoroutine(JumpRoutine(startPosition, targetPosition));
    }

    private void TryMoveOnMovingPlatform(Vector2Int direction)
    {
        if (currentPlatformGroup == null)
            return;

        TileType currentTileType = currentPlatformGroup.GetTileTypeAtLocalCell(currentPlatformLocalCell);
        Vector2Int localTargetCell = currentPlatformLocalCell + direction;
        if (currentPlatformGroup.TryGetTileAtLocalCell(localTargetCell, out MovingPlatformTile platformTile))
        {
            if (currentTileType == TileType.Ice || platformTile.IsIce)
            {
                isMoving = true;
                StartCoroutine(IceSlideOnMovingPlatformAndReleaseRoutine(direction));
                return;
            }

            StartCoroutine(MoveOnMovingPlatformRoutine(transform.position, platformTile.LocalCell));
            return;
        }

        if (currentTileType == TileType.Ice)
        {
            isMoving = true;
            StartCoroutine(IceSlideOnMovingPlatformAndReleaseRoutine(direction));
            return;
        }

        Vector2Int worldTargetCell = WorldToCell(currentPlatformGroup.GetWorldPositionForLocalCell(localTargetCell));
        DetachFromMovingPlatform();
        gridPosition.Cell = WorldToCell(transform.position);
        TryMoveToWorldCell(worldTargetCell, direction, transform.position);
    }

    private IEnumerator IceSlideOnMovingPlatformAndReleaseRoutine(Vector2Int direction)
    {
        yield return IceSlideOnMovingPlatformRoutine(direction);
        isMoving = false;
    }

    private bool TryAttachToMovingPlatformAtCurrentPosition()
    {
        if (TryGetMovingPlatformAtWorldPosition(transform.position, out MovingPlatformTile movingPlatformTile))
        {
            AttachToMovingPlatform(movingPlatformTile);
            return true;
        }

        return false;
    }

    private void AttachToMovingPlatform(MovingPlatformTile tile)
    {
        if (tile == null || tile.Group == null)
            return;

        Vector3 worldPosition = tile.transform.position + Vector3.up * movingPlatformRideHeight;
        currentPlatformGroup = tile.Group;
        currentPlatformLocalCell = tile.LocalCell;
        transform.position = worldPosition;
        transform.SetParent(currentPlatformGroup.transform, true);
        transform.localPosition = new Vector3(
            currentPlatformLocalCell.x * cellSize,
            movingPlatformRideHeight,
            currentPlatformLocalCell.y * cellSize);
        gridPosition.Cell = WorldToCell(transform.position);
        currentPlatformGroup.NotifyPassengerBoarded(tile);
    }

    private void DetachFromMovingPlatform()
    {
        if (currentPlatformGroup == null)
            return;

        MovingPlatformGroup platformGroup = currentPlatformGroup;
        MovingPlatformTile currentTile = null;
        platformGroup.TryGetTileAtLocalCell(currentPlatformLocalCell, out currentTile);
        transform.SetParent(null, true);
        currentPlatformGroup = null;
        currentPlatformLocalCell = Vector2Int.zero;
        platformGroup.NotifyPassengerLeft(currentTile);
    }

    private bool TryGetMovingPlatformAtWorldPosition(Vector3 worldPosition, out MovingPlatformTile tile)
    {
        int hitCount = Physics.OverlapBoxNonAlloc(
            worldPosition + Vector3.up * 0.1f,
            new Vector3(cellSize * 0.3f, 0.6f, cellSize * 0.3f),
            queryHits,
            Quaternion.identity,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Collide);

        for (int i = 0; i < hitCount; i++)
        {
            tile = queryHits[i].GetComponent<MovingPlatformTile>();
            if (tile == null)
                tile = queryHits[i].GetComponentInParent<MovingPlatformTile>();

            if (tile != null)
                return true;
        }

        tile = null;
        return false;
    }

    public void HandleTrapCollision(TrapElementRuntime trap)
    {
        if (trap == null || isTrapDying || isFalling)
            return;

        StartCoroutine(TrapDeathRoutine());
    }

    private void FaceDirection(Vector2Int direction)
    {
        Vector3 forward = Vector3.zero;

        if (direction == Vector2Int.up) forward = Vector3.forward;
        else if (direction == Vector2Int.down) forward = Vector3.back;
        else if (direction == Vector2Int.left) forward = Vector3.left;
        else if (direction == Vector2Int.right) forward = Vector3.right;

        if (forward != Vector3.zero)
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }
}
