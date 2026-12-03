# 002: Alpha, and a full screen with black bars

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** content, rendering

## The goal

Give the first set its own name, and make the board look right on an ultrawide display.

## What we did

**The set is now Alpha.** `Set/AlphaOne/AlphaOne.json` became `Set/Alpha/Alpha.json`; its set name is "Alpha" (was "Alpha One") and its code is `ALPH` (was `ALP1`). All 277 card ids changed from `ALP1-…` to `ALPH-…`, as did the art file names beside them, the deck in `Actor/Abbazagorath/Abbazagorath.json`, the test (`MatchTests.cs`), the example in `RuleData.cs`, `AppData/README.md`, `Dungine-Series-Conventions.md`, and the two mentions in `docs/lore/Carried-Over.md` and `001-setup.md`. Where those said "Alpha One" they now say "Alpha".

**Full screen.** The game had no full screen at all, and the window's largest size was held to the desktop at the board's ratio. F11 now switches to full screen and back, once play has begun (the key is in `Game/Input.json`, as `fullScreen`). In full screen the board keeps its 1200×700 ratio, centered, with black bars where the display is wider or taller; the table colors no longer stretch out into the bars. Going back restores the window size and its limits.

## Decisions and trade-offs

- **Decision:** borderless full screen (the display's own resolution) rather than a display-mode change, so alt-tabbing is quick and nothing is left to restore if the game closes.
- **Decision:** the bars are drawn last, over everything, so an effect that reaches past the board cannot show in them.
- **Decision:** the intros and title screen are unchanged; F11 only works on the board.

## Verification

On Windows 11: Release build with no warnings, and 62 of 62 tests passed. From a fresh copy of the repository, `dotnet publish -r win-x64` made a 41 MB `TheLichKing.exe` and a 16 MB `AppData.pak`. The exe, copied alone with the pak to an empty folder, ran, unpacked `AppData/` with `Set/Alpha`, showed the title, and went into a match with Alpha cards in hand; the window was 1200×700 inside.

Not checked: full screen itself. The test machine has a 3440×1440 display, but the key presses sent from the build tools reached another window instead of the game, so F11 was never seen working. The bars' size comes from the same fit as the board, but it needs a look on the ultrawide. macOS was not run.

## What's next

Look at F11 on the ultrawide display; check macOS.
