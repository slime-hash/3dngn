# Project Documentation

This folder is the entry point for the project's technical documentation.

## Docs

- [Architecture](./Architecture.md)
- [Runtime Systems](./RuntimeSystems.md)
- [Chunk Constructor](./ChunkConstructor.md)
- [Extension Guide](./ExtensionGuide.md)
- [Project Map](./ProjectMap.md)

## Scope

The documentation above is based on the current codebase under `Assets/projects`.
It describes what is already implemented, not what the project might become later.

## Design docs (not yet implemented)

Planned features, designed but not coded yet — read these before starting implementation:

- [Piston Trap Design](./PistonTrap-Design.md) — новая ловушка-поршень, полный дизайн (данные, runtime, авторинг, интеграция с движением игрока). Ждёт готовую 3D-модель.
- [Obstacle Visual Sets Design](./ObstacleVisualSets-Design.md) — переименование `Wall` → `Obstacle` и система автоподбора визуала препятствий по соседям. Независима от поршня, можно делать параллельно.
