<!-- 261203_code -->
<!-- 261203_documentation -->

# 002: Alpha, and a full screen with black bars

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** content, rendering

## The goal

Give the first set its own name, and make the board look right on an ultrawide display.

## What we did

**The set is now Alpha.** `Set/AlphaOne/AlphaOne.json` became `Set/Alpha/Alpha.json`; its set name is "Alpha" (was "Alpha One") and its code is `ALPH` (was `ALP1`). All 277 card ids changed from `ALP1-…` to `ALPH-…`, as did the art file names beside them, the deck in `Actor/Abbazagorath/Abbazagorath.json`, the test (`MatchTests.cs`), the example in `RuleData.cs`, `AppData/README.md`, `Dungine-Series-Conventions.md`, and the two mentions in `docs/lore/Carried-Over.md` and `001-setup.md`. Where those said "Alpha One" they now say "Alpha".

**Full screen, maximize and any window shape.** The game had no full screen, and the play window was locked to the board's ratio and capped at the largest window of that ratio, so maximizing or dragging an edge on an ultrawide did nothing useful (the window was snapped back, leaving the board at the far left). The lock and the cap are gone: the window now resizes and maximizes freely, down to the 1200×700 minimum. The board always keeps its own 1200×700 ratio, centered, with black bars where the window is wider or taller. F11 (`fullScreen` in `Game/Input.json`) switches to a borderless full screen and back, once play has begun.

## Decisions and trade-offs

- **Decision:** borderless full screen (the display's own resolution) rather than a display-mode change, so alt-tabbing is quick and nothing is left to restore if the game closes.
- **Decision:** the bars are always drawn, last and over everything, so an effect that reaches past the board cannot show in them; the table colors no longer stretch past the board.
- **Decision:** the intros and title screen are unchanged; F11 only works on the board.

## Verification

On Windows 11: Release build with no warnings, and 62 of 62 tests passed. From a fresh copy of the repository, `dotnet publish -r win-x64` made a 41 MB `TheLichKing.exe` and a 16 MB `AppData.pak`. The exe, copied alone with the pak to an empty folder, ran, unpacked `AppData/` with `Set/Alpha`, showed the title, and went into a match with Alpha cards in hand; the window was 1200×700 inside.

Window sizing was checked from a fresh copy of the repository, published for `win-x64`, started on the board (the scratch copy's `Game/Flow.json` was set to `["Board"]` for the test; the repository's is unchanged), and driven with window calls only: it resized to 1800×800 (client 1784×761), went back to 1200×700, and maximized to the 3440×1440 display, where the board was drawn centered with black on its left. Nothing was sent as key presses or clicks to other windows.

Not checked: F11 itself (that needs the game in front, and I did not send key presses to a desktop in use); the right-hand bar in the maximized shot, which was covered by another window; macOS.

## What's next

Look at F11 and a maximized window on the ultrawide; check macOS.
