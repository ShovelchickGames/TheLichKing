# The Lich King: Known issues

Version 1.0.0.0 (2026-12-03).

- **The game has not been run on screen since the review changes.** Chapters 013 to 023 changed the board, the hand, the life changes, the sort label, the subtype line, the bars and the quit questions in code and data. The tests pass (89 of 89) and a published copy starts from a fresh folder, but nothing was watched in play after chapter 012. Check these first.
- **Windows is mostly untested.** Chapter 012 checked the quit questions on Windows 11 from a fresh publish. Nothing else was checked there in this iteration.
- **macOS was built and published, not played.** On macOS (arm64) the build, the tests and a Release publish all succeed, and a fresh copy unpacks `AppData` and runs for twelve seconds with no error. The window was not looked at.
- **Building needs a preview of the .NET 11 SDK.** `global.json` asks for SDK 11.0.100 and allows a preview. See [the source README](../src/README.md).
- **Publishing gives an SDK warning.** `NETSDK1244` says `IncludeAllContentForSelfExtract` enables a legacy mode that extracts managed assemblies to disk at startup. The game works with it; it is left in pending a decision.
- **Close during a match ends the game at once.** The Close button asks no question on the board, only on the title screen. Esc on the board asks to forfeit.
- **The computer does not cast interrupts.** It discards them first. Only the player can use them.
- **Charm and Relic have no rules.** The loader refuses a card of either type, and no card has one.
- **Five phases are only shown.** Start, Draw, Mana, Secondary and Cleanup appear in the phase strip but are not separate steps. Only Primary, Combat and End light up.
- **The destroyed count is always 0.** It is a placeholder for a future mechanic.
- **Rarity is only on Beta.** Alpha, The Rogue and The Dragon have no rarities, so the Rarity sort puts their cards first. Epic is defined but no card has it.
- **Placeholder set icons.** The icons of Alpha, Beta, The Rogue and The Dragon are plain stand-ins.
- **Art only for Alpha and Beta.** The Rogue's and The Dragon's cards, and the mobs' cards, have an empty picture window. Mob cards get no set icon.
- **Cards at rest in hand have no art.** It shows once a card is raised, enlarged, dragged or on the board.
- **"Cannot be played" is broad.** A card's cost circle is dark red whenever it cannot be dragged right now, so a sorcery or creature shows red during the opponent's turn. Whether that is the intended meaning has not been confirmed.
- **Shagobeth has no title in data.** The brief names "Shagobeth, the Forsaken", but `Actor/Shagobeth/Shagobeth.json` has no title, and nothing shows one.
- **Sliding phase box and life flashes** were checked only in still frames made from forced states; they have not been watched with real play.
- **Memory during a drag-resize is not measured.** Chapter 018 bounds the font's memory by reasoning, not by measurement.
- **Locked restore for a publish is not verified** for every platform; the lock files are committed for a build and restore only.
- **Updating an install.** A published game unpacks `AppData.pak` only the first time it runs; delete the `AppData` folder beside it to get new data.
