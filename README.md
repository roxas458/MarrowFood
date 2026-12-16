# MarrowFood
Interactive food and drinks for BONELAB, targeting Quest 3 and Patch 6.

## 0.1.0 — Simulation foundation
This is a source-only development milestone, not an installable mod. The portable core implements finite-volume transfer, color/density mixing, mass, cap hysteresis, and bite gating. Unity/Marrow grips, runtime binding, IL2CPP component registration, audio/visual assets and device validation are subsequent milestones.

## Build and test
Install .NET 8 SDK and run:
`dotnet run --project tests/MarrowFood.Tests -c Release`

The core targets .NET Standard 2.1 to allow reuse from a future .NET 6 code mod. No game binaries are distributed. Use the interop assemblies generated for your exact game/loader version when integrating the plugin. Build the Android content pallet separately in the matching Marrow SDK Unity project.

See [architecture](docs/architecture.md).