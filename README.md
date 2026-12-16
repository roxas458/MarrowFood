# MarrowFood
Interactive food and drinks for BONELAB Patch 6 / Quest 3.

## 0.4.0 — Advanced Liquid Simulation & Drink Interactions
Source milestone: eating, captive flip-top packaging, approximate ballistic streams, cup receivers, mixing, overflow and drinking, generated glassware and basic liquid visualization. Not an installable release.

- Core: `dotnet run --project tests/MarrowFood.Tests -c Release`
- [Food integration](docs/food-integration.md)
- [Packaging integration](docs/packaging-integration.md)
- [Liquid integration](docs/liquids-integration.md)
- [Architecture](docs/architecture.md)

CI tests the portable core only. Game DLL and Android pallet require matching external SDK and interop assemblies. No game binaries are distributed.