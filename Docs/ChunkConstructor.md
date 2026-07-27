# Chunk Constructor

## Purpose

The Chunk Editor is a Unity Editor tool for authoring `ChunkData` assets visually.

It replaces manual coordinate entry with Scene View painting.

## How to Open It

Use:

`Tools > Chunk Editor`

Then select or assign a `ChunkData` asset.

## Main Fields

At the top of the window you work with:

- `Active Chunk`
- `LevelData Target`
- brush selection
- edit mode toggle
- legend toggle

`LevelData Target` can auto-assign if there is exactly one `LevelData` object in the scene.

## Core Workflow

1. Create a `ChunkData` asset via `Create > Levels > Chunk Data`.
2. Select the asset or drag it into `Active Chunk`.
3. Enable `Edit Mode`.
4. Choose a brush.
5. Click cells in the Scene View.
6. Use `Preview` to push the chunk into the scene `LevelData`.

## Grid Rules

- The grid is centered around `0,0`.
- Default size is `21 x 21`.
- For odd sizes, the grid is symmetric around the origin.
- Scene painting happens on the X/Z plane at Y = 0.

## Tile Brushes

Supported brushes:

- `Floor`
- `Wood`
- `Ice`
- `Fragile`
- `Void`
- `IntactVase`
- `CrackedVase`
- `Wall`
- `Entry`
- `Exit`
- `EraseObject`

Special behavior:

- `Entry` and `Exit` only set the special cell. They do not force a floor tile underneath.
- `Wall` requires a prefab before painting.
- `Wood` can be rotated by 90 degrees in the editor.

## Moving Platform Authoring

Moving platforms are authored inside each `ChunkData` asset through the `MovingPlatforms` list.

Each moving platform can contain:

- `Tile Local Cells`
- `Path Cells`
- platform type
- wave settings

### Tile Local Cells

Each local tile cell can store:

- local cell position
- tile type
- quarter-turn rotation
- wood variant

This allows mixed wood and ice tiles in the same platform group.

### Path Cells

Each path cell stores:

- position as `Vector3`
- `Move Speed`
- optional `Pause After`
- optional pause duration

The path cells are the motion route for the whole group.

## Wave Settings

Moving platforms support a shared wave concept through:

- `waveId`
- `useWaveController`
- `useCustomWaveDelay`
- `waveDelay`
- `MovingPlatformWaves`

The current editor and runtime setup supports both shared wave timing and per-platform override.

## Rotating Trap Authoring

Trap groups are authored directly in the chunk editor as:

- parent pivot
- child elements
- ordered actions

You can:

- add a trap group at the hovered cell
- add or remove child elements
- add rotate or move actions
- move pivot and elements with Scene handles

## Preview / Export

`Preview` writes the current chunk into the scene `LevelData`.

Then `LevelView` rebuilds the runtime representation so you can test the result without manual prefab placement.

## Validation and Migration

`ChunkData.OnValidate()` clamps and normalizes data.

It also migrates older serialized forms into the current layout:

- centered coordinates
- moving platform tile cell structure
- moving platform path cell structure
- wave settings

## Practical Editing Rules

- Keep `EntryCell` and `ExitCell` inside bounds.
- Use `Void` to remove tile and object data from a cell.
- Treat the chunk asset as the canonical editable artifact.
- Do not edit runtime scene objects as the source of truth for chunk layout.
