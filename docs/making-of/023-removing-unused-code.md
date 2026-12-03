<!-- 261203_code -->
<!-- 261203_documentation -->

# 023: Removing unused code

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** cleanup

## The goal

A review with the compiler's unused-code analyzers and a scan for members nothing references found a little code and content that did nothing.

## What we did

- **`UiFont`:** `DrawMiddleTurned` and `DrawOnArc`, text drawn along a curve, which nothing called.
- **Dead members:** `ConfirmDialog.Close`, `ShovelchickIntro.IsComplete`, and two unused parameters of `CardRenderer.DrawCompactFrame`.
- **Guards that cannot be reached:** the empty-order checks in the board's `SortHand` and `ApplySort` (an empty `handSortButton.order` is refused at load since chapter 013).
- **The Dungine splash's fallback:** `DungineIntroScene.Start` skipped the splash when `Dungine/Dungine.json` was missing. A missing file is an error everywhere else, so the scene is now made directly. The guard in `SceneFlow` that existed for that fallback went with it.
- **Test `using` lines** that nothing needed, including `using TheLichKing;` in files already inside that namespace.
- **Fonts:** `Inconsolata-Bold`, `LiberationSans-Regular` and `-Bold` and their licence files, about 930 KB, referenced by nothing. The game uses `EmberkeepSans`.

## Decisions and trade-offs

- **Decision:** left alone, as the owner chose: the unreferenced actor and mob art, `Boss/TheLadies`, and the data-only fields `Biography` and `Description`.
- **Trade-off:** a game with no `Dungine/Dungine.json` now stops with an error naming it instead of skipping the splash. Remove `DungineIntro` from `Game/Flow.json` to leave it out.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 89 of 89; a second pass of the analyzers found only the redundant `using TheLichKing;` lines, now removed. Not run: the game.

## What's next

The unreferenced art in `AppData` waits until those characters and mobs are in a match.
