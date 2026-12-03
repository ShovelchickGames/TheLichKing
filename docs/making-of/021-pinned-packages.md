<!-- 261203_code -->
<!-- 261203_documentation -->

# 021: Pinned packages and the SDK note

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** build

## The goal

MonoGame was referenced as `3.8.*`, so two machines could restore different versions, and nothing recorded what was restored. The game also needs a preview .NET SDK, which a new contributor or a build service would not expect.

## What we did

- `MonoGame.Framework.DesktopGL` is pinned to 3.8.6.1, the version it was already resolving to, and the one the `mgcb` tools in `.config/dotnet-tools.json` use.
- `Directory.Build.props` turns on NuGet lock files. Each project now has a `packages.lock.json` (new, to be committed). With `ContinuousIntegrationBuild=true` a restore uses only what they say.
- `src/README.md` says that the game needs a preview of the .NET 11 SDK for now, that packages are pinned, and that warnings are errors.

## Decisions and trade-offs

- **Decision:** the target framework and SDK are not changed. `net11.0` is the series' choice, and changing it needs the owner's say. The SDK requirement is documented instead.
- **Trade-off:** a package update is now two steps: change the version, then commit the new lock files.

## Verification

`dotnet restore`, `dotnet build` (0 warnings, 0 errors) and `dotnet test` (87 of 87) work, and a restore with `ContinuousIntegrationBuild=true` passes against the new lock files. Not done: a `dotnet publish` for `win-x64` or `osx-*` with locked restore, which may need lock entries for those runtimes; and no CI service exists to try it on.

## What's next

Try a locked-mode publish for each platform, and switch to the final .NET 11 SDK when it ships.
