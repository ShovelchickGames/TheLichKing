<!-- 261203_code -->
<!-- 261203_documentation -->

# 019: Tidying leftovers

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** repository

## The goal

Three things carried over from The Dragon, or typed wrongly, were doing nothing or pointing nowhere.

## What we did

- **`AGENT.md`** linked to `Dotnet-CSharp-Coding.agent.agent.md` and `Agent-MonoGame-Core.md`, which do not exist. They now point to `Dotnet-CSharp-Coding.agent.md` and `MonoGame-Core.agent.md`.
- **Four `dragon-*bit.png` files** at the repository root (about 530 KB) were referenced by nothing, and are removed. They stay in the git history.
- **The MonoGame content pipeline** had an empty `Content.mgcb`, the `MonoGame.Content.Builder.Task` package and a `MonoGameContentReference`, and the game set `Content.RootDirectory`. All of it is removed, since the game loads everything from `AppData`. The build no longer runs the content builder.

## Decisions and trade-offs

- **Decision:** `.config/dotnet-tools.json` still lists the `mgcb` tools, which nothing runs now. They are kept so that the editor is at hand if a later game does want compiled content; delete the file if not.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 87 of 87. Not done: a `dotnet publish`, and running the game.

## What's next

Decide whether to keep the tool manifest.
