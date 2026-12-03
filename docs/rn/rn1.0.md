# The Lich King: Version 1.0 release notes

Released 2026-12-03 as version 1.0.0.0. This closes *The Lich King* iteration; the next game in the series is not yet named.

## What this version is

A one-player card battle for Windows and macOS (MonoGame DesktopGL, .NET 11). You play Shagobeth with a 40-card purple deck from the Beta set, against Zombies, Rats and Bats in turn. See the [manual](../man/README.md) for how to play.

## Highlights

- **Interrupts and a stack.** Interrupt cards can be dragged from your hand on either side's turn. They wait on a stack for about a second and a half, and the newest resolves first, so the other side can answer. An interrupt whose creature has gone does nothing.
- **Rarities and a second set.** Beta reprints every Alpha card under the same name and adds Ward the Eclipse. Beta's cards are Common, Uncommon or Rare, and their set icons are painted in those colours. The Rarity sort now sorts Beta's cards; cards without a rarity sort first.
- **Art for both sets.** Alpha's 276 and Beta's 277 cards each have a picture. The Rogue, The Dragon and the mobs' cards do not yet.
- **A board that keeps its shape.** The board opens at 1280×720, cannot be made smaller, and keeps its 16:9 shape while you resize it. F11 goes full screen once play begins.
- **Questions before leaving.** Esc during a match asks whether to forfeit. Esc, or the window's Close button, on the title screen asks whether to exit.
- **Larger text on large cards.** Rules text is bigger on a hovered or enlarged card, and shrinks to fit.

## Changes to data and files

If you edit or mod `AppData/`:

- **`Card/Library.json` is new and required.** It names the set folder (`Set`), the folders of the owners of cards (`Mob`) and the file type of card art (`.png`).
- **`Game/Flow.json`** has a `questions` list: `Title` asks `exit` and `Board` asks `forfeit`. A question must be written in `Game/Dialog.json`, which now says what yes does (`onConfirm`: `ExitGame` or `ReturnToTitle`).
- **`GameBoard/GameBoard.json`** gained `colors.bars` and `colors.zoomGlow`, `pileBadges.reservedDigits`, and in `text`: `lifeLoss`, `lifeGain`, `ellipsis`, `frameSubtype`, `subtypeUppercase` and `sortLabels`. Each sort key needs a label.
- **`Card/Frames.json`** gained `costDisc`, `notch`, `glowColors` and `compact.costCoverOffset`.
- **`Game/Game.json`** and the dialog file are checked at load: a window size of zero or a design size of zero is an error.
- **A published game unpacks `AppData.pak` only once.** When updating an existing install, **delete its `AppData` folder** so the new files are unpacked. The unpacked folder records the game's version in `AppData.version`.

## Changes to the game's rules

- With casting not spending mana, an interrupt is limited by the Mana Well, as other cards are.
- The computer discards its interrupts first, since it cannot cast them yet.
- A later copy of a card cannot be hit by an interrupt aimed at an earlier copy of the same card.

## Known issues

See [Known issues](../KNOWN-ISSUES.md). The main ones: the game has not been run on screen since the review changes, Windows has been checked only for the quit questions, the Close button ends a match without asking, and the computer does not cast interrupts.

## Credits

Fonts: Emberkeep Sans under the SIL Open Font License; see [Notices](../NOTICES.md). Beta's card art was added in commit `32d4b29`, after the Beta set itself (see [making-of 005](../making-of/005-beta-set.md)).
