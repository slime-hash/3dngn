# Extension Guide

## Rule One

If the feature should be editable in the constructor and survive regeneration, put it in `ChunkData` first.

If the feature is only runtime behavior, add it to the runtime layer and expose enough data for the constructor to author it.

## Adding a New Tile Type

You must update all layers that know about tile identity:

- `TileType` in `Assets/projects/scripts/ChunkData.cs`
- brush list in `ChunkBrush`
- chunk painting rules in `ChunkData.ApplyBrush`
- preview color in `ChunkEditorWindow.GetTileColor`
- scene prefab mapping in `LevelView.GetTilePrefab`
- gameplay rules in `GridMovement`
- any tile-specific runtime component if needed

If the new tile changes player movement, update `GridMovement` first.

## Adding a New World Object

Current object flow:

- authored through `ChunkData`
- instantiated by `LevelView`
- queried or mutated through `LevelData`

To add a new object type:

1. Extend `WorldObjectType`.
2. Store any extra prefab or config data in `ChunkObjectData` if needed.
3. Add a prefab mapping in `LevelView.GetObjectPrefab`.
4. Add gameplay handling in `GridMovement` or a new runtime component.

If the object only affects visuals, the runtime work can stay in `LevelView`.

## Adding a New Hazard or Trap

Use the existing trap pattern as the reference:

- data lives in `ChunkData`
- runtime object is created by `LevelView`
- gameplay callbacks flow into `GridMovement`

If the hazard has its own lifecycle, create a dedicated runtime component rather than hard-coding everything into `GridMovement`.

## Adding a New Moving Platform Behavior

Use the current moving platform stack:

- `MovingPlatformChunkData` stores authoring data
- `LevelData` converts it into runtime snapshots
- `LevelView` instantiates `MovingPlatformGroup`
- `MovingPlatformGroup` owns motion logic
- `MovingPlatformTile` owns per-tile local metadata

The safe extension points are:

- `MovingPlatformChunkData.PathCellData`
- `MovingPlatformChunkData.TileLocalCellData`
- `MovingPlatformGroup.Initialize`
- `MovingPlatformGroup.Update`
- `GridMovement` attachment and slide rules

If movement timing changes, keep the data-driven timeline in `MovingPlatformGroup` instead of adding per-tile coroutines.

## Adding a New Trap Group Action

The current trap action system is ordered and snapshot-driven.

To add a new action:

1. Extend `TrapGroupActionType`.
2. Extend `RotatingTrapStepData`.
3. Extend the editor UI in `MovingPlatformChunkDataDrawer` or `ChunkEditorWindow`.
4. Implement a matching runtime step in `RotatingTrapGroup.ExecuteStep`.

## Changing Player Movement Rules

`GridMovement` is the only place that should decide:

- when the player moves
- when the player slides
- when the player attaches to a platform
- when the player falls
- when the player dies

Do not encode movement rules inside scene prefabs unless the behavior is purely visual.

## Adding a New Fail State

Add a dedicated coroutine or state branch in `GridMovement` if the fail state is player-specific.

Use the current patterns as references:

- `VoidMoveRoutineInternal`
- `IceVoidMoveRoutineInternal`
- `CollapseFallRoutine`
- `TrapDeathRoutine`

If the fail state must be reusable across hazards, create a separate component and call back into `GridMovement`.

## Adding a New Chunk Rule

Chunk assembly is handled in `LevelData`.

Safe extension points:

- `CreatePlacedChunk`
- `MergeChunk`
- `BuildFromChunks`
- `GenerateRuntimeLevel`
- `AdvanceWindowIfNeeded`

This is where you should add new rules for:

- chunk attachment
- chunk replacement
- chunk compatibility checks
- runtime chunk selection

## Adding New UI or Feedback

Pure feedback belongs in presentation:

- `SmoothCameraFollow`
- dedicated particle or VFX prefabs
- materials and shader properties
- scene-level UI objects

If feedback depends on gameplay state, the gameplay state should stay in `LevelData`, `GridMovement`, or a dedicated runtime component.

## Adding New Camera Logic

Use `SmoothCameraFollow` as the current integration point.

It already handles:

- target tracking
- smoothing
- lag-based orthographic size change

If you need more camera reactions, add them there instead of duplicating camera code elsewhere.

## Do Not Break These Invariants

- `ChunkData` remains the editable source of truth.
- The scene is a runtime representation, not canonical storage.
- `LevelData` owns runtime layout state.
- `GridMovement` owns player state transitions.
- Runtime components must unregister from `LevelData` when destroyed.

## Needs Verification

The inspected codebase does not contain a dedicated enemy system.

If you want to add enemies, you will need to define:

- a data model in `ChunkData`
- a runtime prefab instantiation path in `LevelView`
- gameplay interaction rules in `GridMovement` or a new system
