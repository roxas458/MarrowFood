# MarrowFood
Interactive food and drinks for BONELAB Patch 6 / Quest 3.

## 0.2.0 — Interactive Food & Eating System
Source development milestone: portable liquid and bite simulation, experimental IL2CPP food component, held-object binding via BoneLib, staged visuals, sound and crumbs, Unity food prefab generator. Not an installable release. Core tests run in GitHub Actions; game references and Unity/Quest validation are required.

- Core: `dotnet run --project tests/MarrowFood.Tests -c Release`
- Game plugin and prefab generation: [integration guide](docs/food-integration.md)
- [Architecture](docs/architecture.md)

Do not commit game binaries or generated proprietary interop assemblies.