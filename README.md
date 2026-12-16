# MarrowFood
Interactive food and drinks for BONELAB Patch 6 / Quest 3.

## 0.6.0 — Quest 3 Performance & Runtime Stability
Source milestone: central beverage scheduler, bounded ray budget, inactive object handling, provisional respawn reset, cap tuning and periodic diagnostics. Not an installable release.

- Core: `dotnet run --project tests/MarrowFood.Tests -c Release`
- [Food integration](docs/food-integration.md)
- [Packaging integration](docs/packaging-integration.md)
- [Liquid integration](docs/liquids-integration.md)
- [Mobile rendering](docs/mobile-rendering.md)
- [Runtime stability](docs/runtime-stability.md)

CI tests the portable core only. Game DLL and Android pallet require matching external SDK and interop assemblies. No game binaries are distributed.