# src/

Source code goes here.

## Building

- The game targets `net11.0` with C# 15, and `global.json` asks for SDK 11.0.100 and allows a preview (`allowPrerelease`). Until a final .NET 11 SDK is released, install a preview of it to build.
- The packages are pinned: MonoGame is exactly 3.8.6.1, and each project's `packages.lock.json` records the rest. Commit those files with any package change. A build with `ContinuousIntegrationBuild=true` restores only what they say.
- Warnings are errors (see `Directory.Build.props`).

