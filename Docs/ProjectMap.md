# Project Map

## Top-Level Game Folders

This inventory focuses on `Assets/projects`, which is the game-specific part of the project.

### `Assets/projects/scripts`

Core gameplay code, runtime managers, and editor tools.

Important files:

- `LevelData.cs`
- `LevelView.cs`
- `GridMovement.cs`
- `ChunkData.cs`
- `MovingPlatformGroup.cs`
- `MovingPlatformTile.cs`
- `MovingPlatformWaveController.cs`
- `RotatingTrapGroup.cs`
- `TrapElementRuntime.cs`
- `FragileTile.cs`
- `VaseBehavior.cs`
- `SmoothCameraFollow.cs`
- `EmissionPulse.cs`
- `Editor/ChunkEditorWindow.cs`
- `Editor/ChunkTileDataDrawer.cs`
- `Editor/MovingPlatformChunkDataDrawer.cs`
- `Editor/MovingPlatformPathCellDataDrawer.cs`
- `Editor/MovingPlatformTileLocalCellDataDrawer.cs`

### `Assets/projects/input`

Input System assets and generated code.

Important files:

- `PlayerInputActions.inputactions`
- `PlayerInputActions.cs`

Current gameplay input surface:

- `Gameplay/Move`

### `Assets/projects/level`

Chunk assets used for runtime level generation.

Observed structure:

- root chunk library assets: `1.asset` through `30.asset` with a few duplicate-name variants like `1 1.asset`
- dedicated start chunk folder: `Assets/projects/level/start`

The scene `LevelData` currently points to:

- `startChunkFolder = Assets/projects/level/start`
- `chunkFolder = Assets/projects/level`

### `Assets/projects/prefabs`

Gameplay prefabs and related scene objects.

Subfolders:

- `tiles`
- `objects`
- `enwirement`

Important examples:

- `tiles/tile.prefab`
- `tiles/wood.prefab`
- `tiles/wood 1.prefab`
- `tiles/ice.prefab`
- `tiles/ice_move.prefab`
- `tiles/wood_move.prefab`
- `tiles/wood_move 1.prefab`
- `tiles/movingPlatform.prefab`
- `tiles/brokeTilePar.prefab`
- `objects/vase.prefab`
- `objects/vase 1.prefab`
- `enwirement/FogPlane.prefab`
- `enwirement/LightningOrbSharpBlue.prefab`
- `enwirement/PowerOrbFireElemental.prefab`

### `Assets/projects/materials`

Scene and gameplay materials.

Important examples:

- `metal.mat`
- `ice.mat`
- `heightFog.mat`
- `eye.mat`
- `vase.mat`
- `tile_broke.mat`

### `Assets/projects/models`

Imported mesh and model sources.

Examples include:

- `def_cube.fbx`
- `wood_table_worn_1k.fbx`
- `vase.fbx`
- `broke_tile_anim.fbx`
- `mangal.fbx`
- `saw.fbx`
- `шипы.fbx`
- `лед.fbx`
- `дерево_горизонт 1.fbx`
- `vamp1.glb`

### `Assets/projects/scenes`

Unity scenes and scene-local assets.

Observed files:

- `SampleScene.unity`
- `SampleScene 1.unity`
- `SampleScene/PostProcessing_Global.asset`

## What Each Folder Is For

- `scripts` is logic and editor tooling.
- `input` is control definition.
- `level` is authored chunk data.
- `prefabs` is reusable runtime presentation.
- `materials` is visual styling.
- `models` is imported source geometry.
- `scenes` is scene bootstrap and presentation setup.

## What Should Stay Out

- Do not put canonical chunk data in the scene hierarchy.
- Do not put hand-authored runtime level layouts in prefab instances if the same data can live in `ChunkData`.
- Do not treat imported model folders as gameplay logic.

## Critical Files

If you only need a small set of files to understand the project, start here:

1. `Assets/projects/scripts/ChunkData.cs`
2. `Assets/projects/scripts/LevelData.cs`
3. `Assets/projects/scripts/LevelView.cs`
4. `Assets/projects/scripts/GridMovement.cs`
5. `Assets/projects/scripts/Editor/ChunkEditorWindow.cs`
6. `Assets/projects/scenes/SampleScene.unity`
7. `Assets/projects/input/PlayerInputActions.inputactions`

## Auxiliary Files

Useful but secondary:

- `SmoothCameraFollow.cs`
- `EmissionPulse.cs`
- `FragileTile.cs`
- `VaseBehavior.cs`
- `RotatingTrapGroup.cs`
- `MovingPlatformWaveController.cs`
- runtime materials and imported model sources
