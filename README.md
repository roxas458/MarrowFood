# MarrowFood
Interactive food and drinks for BONELAB Patch 6 / Quest 3.

## 0.7.0 — Marrow SDK Integration & Build Readiness
Source milestone: Extended SDK authoring adapter, nine spawnable crates, pallet packing entrypoint, experimental pool lifecycle hooks and local/CI build orchestration. Not yet compiled or device-tested as a game mod.

- Core: `dotnet run --project tests/MarrowFood.Tests -c Release`
- [Quest build and installation](docs/quest-build.md)
- [Runtime stability](docs/runtime-stability.md)
- [Mobile rendering](docs/mobile-rendering.md)

CI core tests do not validate game runtime, Unity SDK compilation or Android shader builds. Quest artifacts require real local dependencies. No game binaries are distributed.