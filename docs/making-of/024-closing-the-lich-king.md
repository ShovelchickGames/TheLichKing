<!-- 261203_code -->
<!-- 261203_documentation -->

# 024: Closing The Lich King

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** docs, release

## The goal

Finish *The Lich King*'s iteration at version 1.0.0.0 and record where it ended up. Chapters 001 to 023 each tell one step; this chapter gathers them, says what the game is now, and brings the documents up to it: the changelog, the release notes, the manual, the known issues, the roadmap, the FAQ, the troubleshooting guide, the notices, the lore and the AppData README.

## What we did

In order, the iteration went like this (each step is a chapter):

- **Setup and the rules.** The Dragon's engine and content came across under the new name (001). The first set was renamed Alpha (002), the official card types came in (003) and the official rarities (004), then Beta was added (005) and Shagobeth replaced Abbazagorath as the player (006).
- **The board.** Rarity colours on set icons (007), larger rules text on large cards (008), a board that opens and keeps its shape (009, 010), the portrait gap (011), and the sort arrow and the two questions before leaving (012).
- **A review and its fixes.** The review's findings became chapters 013 (fixes), 014 (splitting the board scene), 015 (layout computed once), 016 (creature identity for interrupts), 017 (fewer file reads), 018 (bounded font memory), 019 and 020 (leftovers and small fixes), 021 (pinned packages), 022 (game-specific values moved into `AppData`) and 023 (unused code and fonts removed).
- **Beta's art.** Beta's 277 card pictures were added after chapter 005 in commit `32d4b29`, with no chapter of their own. Chapter 005 said there was no art; it was correct as of its date, and this chapter records the change.

The owner's commits are the record of the work as it was pushed: `4d47f27` (rarities and Beta), `3618746` (the Shagobeth deck and card presentation), `32d4b29` (Beta's art), and the commits from `9de91fc` to `30a350f` for the board and the review.

The documents were then brought up to date. The CHANGELOG and the release notes (`rn1.0.md`, from the template `rnX.Y.md`) describe version 1.0.0.0. The manual describes the game as it plays: Shagobeth, the ladder of Zombies, Rats and Bats, the phases, interrupts and the stack, sorting, the keys, and the two questions. The known issues and the roadmap list what is not done, separating the owner's plans from the engineering work. The FAQ and troubleshooting guide cover the new files and errors (`Card/Library.json`, the questions in `Game/Flow.json`, `AppData.version`). The notices now list the one font still in the game, Emberkeep Sans, and the NuGet packages. `docs/lore/Mob-Colors.md` was copied from *The Dragon* because the AppData README links to it; the lore notes for the other mobs are not copied yet. The root README was rewritten for the release: it states the status, how to build and publish from source, the controls, the documentation and the licence, and it no longer shows the placeholder logo.

## Verification

Run in this session, on macOS (arm64), on the committed code:

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: 89 of 89 pass.
- `dotnet publish src/TheLichKing.csproj -c Release`: succeeds. It leaves out the front and side views, the Dungine video and `Pak.json` from the pack, and resizes the portraits to 512 pixels. It prints one SDK warning, `NETSDK1244`, which is recorded in the known issues.
- A fresh copy of the published folder, run for twelve seconds: it unpacks `AppData` with `AppData.version` reading `1.0.0.0`, and the log is empty. The window was not looked at, so nothing about its look or play is verified in this session.

Not verified: any play on screen since chapter 012; Windows, apart from chapter 012's quit questions; a publish on Windows; memory during a drag-resize.

## Decisions and trade-offs

- **Decision:** version 1.0.0.0, which is what the project file and `ProjectInfo.cs` already say. The owner had not settled the version; if it should be different, the project file, `app.manifest`, `ProjectInfo.cs`, the CHANGELOG, the release notes and the README badge all change together.
- **Decision:** the lore README is left alone, since it is the owner's file and is empty.
- **Decision:** the README does not claim a platform it has not been checked on. It says what was built and published on macOS, and what was checked on Windows.
- **Trade-off:** the manual describes the game as its data says. Where the data and the brief differ (Shagobeth's title "the Forsaken" is in the brief but not in the data), the difference is listed in the known issues, not resolved here.

## What's next

Run the game on screen once, on macOS and on Windows, from a fresh publish, and then decide whether to ship. Chapter 025 says what the next game should take from this one.
