# Architecture

## Project Overview

This is a tile-based Unity game built around grid movement, chunk assembly, and data-driven runtime generation.

The player moves one cell at a time in the four cardinal directions using `WASD`. The level is not authored as one giant static scene. Instead, the game builds a runtime world from `ChunkData` assets and then instantiates visible objects into the scene.

The scene acts as a presentation and bootstrap layer. The real level definition lives in data.

## Core Source of Truth

`ChunkData` is the authored source of truth for a chunk.

It stores:

- grid size
- entry and exit cells
- tiles
- world objects
- moving platforms
- rotating trap groups

`LevelData` is the runtime orchestrator. It converts chunk assets into runtime snapshots, assembles chunk sequences, manages active chunks, and exposes query APIs for gameplay systems.

`LevelView` is the scene presentation layer. It reads runtime snapshots from `LevelData` and instantiates prefabs for tiles, objects, moving platforms, and trap groups.

## Data Flow

```text
ChunkData asset
  -> LevelData builds runtime chunk snapshot
  -> LevelView instantiates scene objects
  -> GridMovement queries LevelData during play
  -> Gameplay events mutate LevelData runtime state
```

## Main Runtime Responsibilities

- `GridMovement` handles player input, cell-by-cell motion, ice sliding, void falling, fragile tile collapse, vase interaction, moving platform boarding, and trap death.
- `LevelData` stores the current runtime map state and the active chunk window.
- `LevelView` renders the runtime state into the scene.
- `MovingPlatformGroup` runs moving platform motion at runtime.
- `RotatingTrapGroup` runs trap group animation at runtime.
- `FragileTile` and `VaseObstacle` own their own local gameplay lifecycle, but report state changes back to `LevelData`.
- `SmoothCameraFollow` follows the player and adjusts camera framing.

## Scene Role

The scene is not the source of truth for the level layout.

The scene currently hosts:

- `LevelData`
- `LevelView`
- `GridMovement` on the player object
- `SmoothCameraFollow` on the camera
- level-dependent scene objects such as `SpawnPoint`

Runtime chunks, tiles, objects, and hazards are generated from data and then represented in the scene.

## State Separation

### Static data

Static data is everything that should survive a rebuild or be edited in the constructor:

- `ChunkData`
- tile/object/platform/trap definitions
- prefabs referenced by data
- input action asset

### Runtime state

Runtime state is everything that exists only while a level session is running:

- spawned scene objects
- current player position
- current fragile tile and vase state
- active chunk window
- moving platform timing
- rotating trap animation state

### Do not treat as source of truth

The scene hierarchy is a generated representation, not the canonical level definition.

## Major Coupling Points

- `LevelData` feeds `LevelView`.
- `LevelData` is queried directly by `GridMovement`.
- `GridMovement` mutates runtime state through `LevelData` events and helper methods.
- `MovingPlatformGroup` must stay consistent with the path data stored in `ChunkData`.
- `FragileTile` and `VaseObstacle` must unregister themselves from `LevelData` when destroyed.

## Practical Invariant

If a gameplay feature must survive regeneration, it should be stored in data or reconstructed from data.

If a gameplay feature is only visual or momentary, it can stay in scene/runtime state.
