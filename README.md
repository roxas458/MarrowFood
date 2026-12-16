# MarrowFood
Interactive food and drinks for BONELAB Patch 6 / Quest 3.

## 0.8.1 — Compilation Fixes & Android Content Build
Hosted C# plugin compilation against pinned public Patch 6 reference assemblies, with code-only artifact on success. A separate local SDK workflow builds the real Android pallet and validates the complete archive. No claim of Quest runtime compatibility until device tests.

- [CI actions](https://github.com/roxas458/MarrowFood/actions)
- [Full Quest build](docs/quest-build.md)
- [Tester guide](docs/tester-guide.md)
- Core: `dotnet run --project tests/MarrowFood.Tests -c Release`

The code-only artifact does not contain spawnable content. Do not distribute any game dependencies. Unity authoring/packing still requires a prepared SDK project and assigned surface cards.

New SDK project scaffold: see [Quest build](docs/quest-build.md). First code-only 0.8.1 build succeeded; Android content still requires a licensed Unity import and pack.
