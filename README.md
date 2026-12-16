# MarrowFood
Interactive food and drinks for BONELAB Patch 6 / Quest 3.

## 0.5.0 — Advanced Mobile Liquid Rendering & Asset Generation
Source milestone: mobile URP shaders, volume-preserving cylinder plane, acceleration-based surface tilt, stream splash effects, procedural geometry and one-click nine-prefab generation/validation. Not an installable release.

- Core: `dotnet run --project tests/MarrowFood.Tests -c Release`
- [Food integration](docs/food-integration.md)
- [Packaging integration](docs/packaging-integration.md)
- [Liquid integration](docs/liquids-integration.md)
- [Mobile rendering](docs/mobile-rendering.md)

CI tests the portable core only. Game DLL and Android pallet require matching external SDK and interop assemblies. No game binaries are distributed.