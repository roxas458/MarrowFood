# MarrowFood
Interactive food and drinks for BONELAB Patch 6 / Quest 3.

## 0.3.0 — Interactive Packaging & Physical Cap System
Source development milestone. Adds drink container state, physical flip-top cap runtime, joint latch and procedural drink prefab generator to the eating system. Not an installable release. Stream rendering and automatic transfer are not included yet.

- Core: `dotnet run --project tests/MarrowFood.Tests -c Release`
- [Food integration](docs/food-integration.md)
- [Packaging integration](docs/packaging-integration.md)
- [Architecture](docs/architecture.md)

CI tests the portable core only. Game DLL and Android pallet require matching external SDK and interop assemblies. No game binaries are distributed.