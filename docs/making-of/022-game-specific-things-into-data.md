<!-- 261203_code -->
<!-- 261203_documentation -->

# 022: Game-specific things move into AppData

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** data, engine

## The goal

Anything that is not specific to this game belongs in the engine, and anything that is belongs in `AppData`. A review found six places where C# still held something about this game.

## What we did

1. **The game's name.** `Program.cs` no longer falls back to "The Lich King" when `Game.json` cannot be read; it uses the program's own name. `AppDataFolder` tells a published game from a build by the assembly's name, not `nameof(TheLichKing)`.
2. **Quit questions.** The scenes no longer say which question Esc asks. `Game/Flow.json` has `questions` (`Title` asks `exit`, `Board` asks `forfeit`), and each question in `Game/Dialog.json` has `onConfirm` (`ExitGame` or `ReturnToTitle`). `IScene.QuitConfirmation` is gone; `SceneFlow.QuestionFor` answers it. The window's Close button asks a screen's question only when yes leaves the game, as before. A question named in the flow but missing from the dialog file is refused when the game starts.
3. **Cost circle.** `Card/Frames.json` has `costDisc` (`radiusFraction`, `riseFraction`, `textDropFraction`), the numbers that were in `CardRenderer`.
4. **Colours.** `GameBoard.json` `colors.bars` (the bars round the board) and `colors.zoomGlow`.
5. **Text conventions.** `text.lifeLoss` and `lifeGain` (`-{amount}`, `+{amount}`), `ellipsis`, `frameSubtype` with `subtypeUppercase`, and `sortLabels` (a label for each sort key, checked at load), and `pileBadges.reservedDigits` instead of the literal `"00"`.
6. **Where cards live.** `Card/Library.json` names the set folder, the folders of those that own cards (`Mob`) and the type of card art (`.png`). `GameData` reads its folders from it.

`src/AppData/README.md` and `.github/agents/Dungine-Series-Conventions.md` are updated to match. New tests cover the library folders, a bad library file, the flow's questions and their actions, and a missing sort label.

## Decisions and trade-offs

- **Decision:** the action a question takes is data (`onConfirm`), but the list of actions (`ExitGame`, `ReturnToTitle`) is still in code, since each needs code.
- **Decision:** `Card/Library.json` is required, not defaulted; a missing file is an error that names it. Tests that build their own AppData folder now write one.
- **Trade-off:** a game that unpacked an older `AppData` will fail to load until the folder is deleted and unpacked again, since these files are new (the version note from chapter 013 says so).

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 89 of 89 (two new). Not run: the game, so Esc on the title and on the board, the Close button, the life-change amounts, the sort button's label, the subtype on a type line and the bars were not seen working.

## What's next

The review also named things that could move but are design calls (the turn shape and attack order in `Match.cs`, the card schema); they wait for the mechanics to settle.
