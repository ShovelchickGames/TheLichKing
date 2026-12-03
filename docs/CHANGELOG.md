# The Lich King: Changelog

## Version 1.0.0.0 (2026-12-03)

> Please see the [release notes](rn/rn1.0.md) for more details.

*The Lich King* is the fifth game in the series. It builds on *The Dragon's* engine and content. You play Shagobeth against Zombies, Rats and Bats. It adds card types with a stack, rarities, a second set, card art for both sets, and a board that keeps its shape.

### Added

- **Shagobeth as the player**, with a deck of forty purple cards from the Beta set (no more than three copies of any one card).
- **The Beta set** (`BETA`, 277 cards): every Alpha card under the same name, plus one new card, Ward the Eclipse. Every Beta card has a rarity and card art.
- **Rarities** (Common, Uncommon, Rare and Epic), in `Card/Rarities.json`. A card's set icon is drawn in its rarity's colours. Beta uses Common, Uncommon and Rare; Epic is defined but no card has it yet.
- **Card types:** Interrupt, which can be cast on either side's turn and waits on a stack that resolves newest first, and Ritual. Charm and Relic are recognised, but no card may have either type yet.
- **Sorting by Rarity**, which now does something.
- **Larger rules text** on a hovered or enlarged card, with the size set in data.
- **Quit questions:** Esc on the board asks to forfeit; Esc or the window's Close button on the title screen asks to exit.
- **Full screen** with F11 once play begins. The board keeps its shape, with black bars only in full screen on a display of another shape.
- **Data:** `Card/Library.json` names where sets and mob cards are kept; `Game/Flow.json` names each screen's question; `Card/Frames.json` gained the cost circle, notch and glow colours; `GameBoard.json` gained the bar and zoom colours and the words for life changes, ellipses, subtypes and the sort button.
- **Checks at load:** a missing or invalid setting, a question that is not written, a sort key with no label, or an unknown screen in `Game/Flow.json` stops the game with an error naming the file. An unpacked `AppData` folder records the game's version in `AppData.version`, and an error names a mismatch.

### Changed

- **The board window** opens at 1280×720, the board's own shape, and cannot be smaller than that.
- **Casting an interrupt** with `castingSpendsMana` off is limited by the Mana Well, as other cards are.
- **The computer** discards interrupts first, since it cannot cast them yet.
- **Build:** MonoGame is pinned to 3.8.6.1 with NuGet lock files; warnings are errors; the unused MonoGame content pipeline is removed.
- **Code:** the board scene was split into smaller parts, and layout, file reads and the font's memory are cached or bounded. Game-specific values moved from C# into `AppData`.
- **Fonts:** Liberation Sans and Inconsolata are removed; the game uses Emberkeep Sans only.
- **The repository:** the four loose `dragon-*bit.png` images are removed.

### Fixed

- An empty `handSortButton.order` would have crashed the board; it is now refused at load.
- Interrupts remembered where they were cast from even after a match ended, so the next match could animate them from the wrong place.
- An interrupt aimed at a creature could hit a later copy of the same card cast into that slot; it now fizzles.
- An error during the live resize of the window could end the game without the error box; it now shows the error box.
- `AGENT.md` linked to files that did not exist.

### Known issues

See [Known issues](KNOWN-ISSUES.md). The most important: the game has not been run on screen since the review changes, Windows has been checked only for the quit questions, and building needs a preview of the .NET 11 SDK.

---
