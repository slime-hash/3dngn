# Runtime Systems

## Boot Sequence

The runtime path is:

1. `LevelData.Awake()` refreshes chunk libraries in the editor and optionally generates the runtime level.
2. `LevelView.Start()` rebuilds the scene representation from `LevelData`.
3. `GridMovement.Start()` aligns the player spawn to the level entry when configured.
4. `SmoothCameraFollow.Start()` resolves the player target.

The actual gameplay starts once the player is positioned and the runtime chunk layout is in place.

## LevelData

File: `Assets/projects/scripts/LevelData.cs`

`LevelData` is the central runtime manager for the level.

It:

- loads chunks from `Assets/projects/level` and `Assets/projects/level/start` in the editor
- generates a runtime sequence of chunks
- maintains `entryCell`, `exitCell`, `tiles`, and `objects`
- keeps runtime dictionaries for vases and fragile tiles
- raises events when chunks are added or removed
- supports chunk-windowing while the player progresses forward

Important fields:

- `runtimeChunkCount` controls how many chunks are active at once
- `startChunkFolder` points to the dedicated first-chunk folder
- `chunkFolder` points to the general chunk library
- `chunkJoinOffset` controls how the next chunk is attached to the previous one

Runtime chunk state is stored as snapshots, not as live scene references.

## LevelView

File: `Assets/projects/scripts/LevelView.cs`

`LevelView` is the scene renderer for runtime chunk data.

It:

- subscribes to `LevelData.LayoutChanged`
- subscribes to `LevelData.ChunkRemoved`
- subscribes to `LevelData.ChunkAdded`
- rebuilds chunk roots under its own transform
- instantiates tile prefabs, object prefabs, moving platform prefabs, and trap groups

`LevelView` does not decide gameplay. It only presents the data.

## GridMovement

File: `Assets/projects/scripts/GridMovement.cs`

`GridMovement` is the player controller.

It uses the generated `PlayerInputActions` asset and reacts to the `Gameplay/Move` action.

Responsibilities:

- one-cell movement in four directions
- ice sliding
- movement onto and across moving platforms
- void fall and respawn
- fragile tile collapse trigger
- vase cracking and consumption
- trap collision death

State flags used by the controller:

- `isMoving`
- `isFalling`
- `isTrapDying`
- moving platform attachment state

The controller queries `LevelData` for tile and object types instead of reading the scene hierarchy directly.

## FragileTile

File: `Assets/projects/scripts/FragileTile.cs`

`FragileTile` is a self-contained tile lifecycle component.

Behavior:

- becomes armed when the player steps on it
- plays a shake phase
- removes the tile from `LevelData`
- plays blend shape collapse animation
- destroys itself after collapse

The gameplay-relevant removal happens at collapse start, not when the mesh animation finishes.

## VaseObstacle

File: `Assets/projects/scripts/VaseBehavior.cs`

`VaseObstacle` stores whether a vase is intact or cracked.

Behavior:

- registers itself with `LevelData`
- can be cracked by a player hit direction
- updates its blend shape when cracked
- can be consumed when the player reaches a cracked vase

Vase destruction is reflected both in the scene object and in the `LevelData` runtime state.

## MovingPlatformGroup

File: `Assets/projects/scripts/MovingPlatformGroup.cs`

`MovingPlatformGroup` is the runtime controller for a moving platform assembly.

It:

- builds tile instances from runtime snapshot data
- supports `TriggeredOnce` and `AutoLoop`
- supports wave-driven motion
- supports per-path-cell movement speed
- supports optional pause-after-step behavior
- supports wood and ice tile variants inside the same group
- supports parent-child boarding so the player moves with the platform

Platform motion is driven from path-cell data, not from scene-authored animation.

## MovingPlatformWaveController

File: `Assets/projects/scripts/MovingPlatformWaveController.cs`

This is a shared runtime wave registry for auto-loop moving platforms.

It keeps wave timing information keyed by wave id and participant id so a group can register itself and obtain a shared period.

The actual platform motion timeline is still executed by `MovingPlatformGroup`.

## RotatingTrapGroup

File: `Assets/projects/scripts/RotatingTrapGroup.cs`

`RotatingTrapGroup` instantiates trap elements from runtime snapshot data and runs an ordered action list.

Supported actions:

- rotate by delta angle
- move to a target position

`TrapElementRuntime` forwards collision and trigger events back to `GridMovement`.

## SmoothCameraFollow

File: `Assets/projects/scripts/SmoothCameraFollow.cs`

The camera follows the player with `SmoothDamp`.

It also adjusts orthographic size based on how far the camera is lagging behind the target.

The size behavior is driven by:

- `catchUpSize`
- `catchUpDistance`
- `catchUpCurvePower`

## Input

File: `Assets/projects/input/PlayerInputActions.inputactions`

Current input surface:

- `Gameplay/Move`

Bindings are a standard 2D vector composite on `WASD`.

## Presentation Notes

The runtime is intentionally split into:

- data and state management
- scene presentation
- player input and motion
- reusable hazard components

That separation is what makes chunk regeneration and runtime windowing possible without hard-coding the entire level into the scene.
