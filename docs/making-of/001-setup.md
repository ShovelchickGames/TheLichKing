# 001: Setting up from The Dragon

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** tooling

## The goal

Start *The Lich King*, game 5 in the series, from *The Dragon's* engine and content (version 1.0), so that it builds, publishes and runs before anything new is added. The Lich King's story, player character, opponents, colors and new mechanics come next, as the owner directs.

## What we did

- Copied *The Dragon's* repo-wide files (`global.json`, `nuget.config`, `.config/dotnet-tools.json`, the solution), `src/` (engine and `AppData/`), `tests/` and `tools/` from its latest commit (`de04802`), so no `bin/`, `obj/` or untracked files came along. Left out *The Dragon's* `.github/`, docs, README and release notes. *The Dragon's* repository was only read.
- Renamed the project: `TheLichKing.slnx`, `src/TheLichKing.csproj`, namespace `TheLichKing`, `LichKingGame` (was `DragonGame`), `TheLichKing.Tests`, the assembly and manifest name, the address in `ProjectInfo.cs`, and the window title ("The Lich King", in `Game/Game.json` and in the fallback in `Program.cs` used when `AppData` cannot be read). The published game is now `TheLichKing` (`TheLichKing.exe` on Windows), which `AppDataFolder` uses to tell a published game from a build.
- Made a new title word image, `Game/TitleScreen/LichKing.png` ("LICH KING", Arial Black, 2304 px wide, black on transparent, trimmed to its letters, 2304×297), pointed `TitleScreen.json` and `TitleScreenArt.json` at it, and removed the copied `Dragon.png`. The title reads "THE" above "LICH KING". It was drawn with a one-off Swift script on macOS that follows `tools/make-title-art.ps1`, because that script needs Windows; the same script drew "DRAGON" within one pixel of *The Dragon's* image (366 against 365 pixels high).
- Kept every file that was already here exactly as it was: README, AGENT.md, LICENSE, `.gitignore`, `src/README.md`, the `docs/` placeholders (including the empty `docs/lore/README.md`), `agents/` and `.github/`. The copy skipped any file that already existed.
- While this was under way, the owner committed and pushed the copied engine and content as `f357dfe` ("Add playable Lich King card battler", on `development`), together with a change of their own to `.github/workspace/GameName.code-workspace`. Claude made no commits; this chapter, the lore file and the conventions file are not yet committed.
- Added this journal, [`docs/lore/Carried-Over.md`](../lore/Carried-Over.md), and `.github/agents/Dungine-Series-Conventions.md`, *The Dragon's* series conventions updated to say *The Lich King* is the fifth game and to name `src/TheLichKing.csproj`.

## Decisions and trade-offs

- **All of The Dragon's content came across as the baseline:** Abbazagorath as the player with the Red Alpha One deck, Zombies, Rats and Bats as the opponents, the sets AlphaOne, TheRogue and TheDragon with their icons and art, every actor and mob, the frames, the eight phases, the hand, sorting, and life feedback. Nothing in it has been confirmed for *The Lich King*; it will change when the owner sets the story, player, opponents, colors and mechanics.
- **What 041 said to leave behind is still here** (the placeholder set icons, the unused Liberation Sans and Inconsolata Bold fonts, the switched-off sort-aware overlap, Rarity in the sort list, the five shown-only phases). Removing them is a change to the game, so it waits for the owner.
- **The version is still 1.0.0.0** in the csproj, manifest and `ProjectInfo.cs`, as in *The Dragon*, and the README here says v1.0 with a 0.0 badge. None were changed.
- **`src/AppData/README.md` came across as it was**, so its references to chapters (such as 037) mean *The Dragon's* chapters.
- **`docs/lore/README.md` is the owner's file and is empty**, so it was left alone; `Carried-Over.md` sits beside it without an index entry.

## Verification

On macOS (arm64): restore and Release build with no warnings or errors; 62 of 62 tests passed. From a fresh copy of the repository (no `bin/` or `obj/`), `dotnet publish -r osx-arm64` made a 41 MB `TheLichKing` and a 17 MB `AppData.pak`, and `-r win-x64` made a 43 MB `TheLichKing.exe` and the same pak. The macOS executable, copied alone with the pak into an empty folder, ran without errors, unpacked `AppData/` on first run (with `LichKing.png` and the new window title), opened a 1000×700 window and later a 1200×700 one, and on a second run left `AppData/` untouched.

Not checked: what the screens look like (Screen Recording permission was not granted, so no screenshots were taken); clicking through the title to a match; running the Windows executable, and building or publishing on Windows (this machine is a Mac).

## What's next

The Lich King's story, player character, opponents, colors and new mechanics, as the owner directs.
