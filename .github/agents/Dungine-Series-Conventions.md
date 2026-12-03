# Series conventions

Copied from *The Dragon* (which copied it from *The Rogue*), because `AGENT.md` here does not contain it. Update this file when a convention changes.

These games form a series that builds toward a complex card/RPG. *The Knight*, a simple card game, is the first, *The Wizard* is the second, *The Rogue* is the third, *The Dragon* is the fourth (its iteration closed at version 1.0 on 2026-12-03), and *The Lich King*, this game, is the fifth. *The Lich King* builds on *The Dragon's* engine and content. Each game is its own MonoGame project in its own repository. Copy this section into each new game and update it there when a convention changes. When an earlier game's repository is available, treat it as read-only reference unless the owner asks for a change to it.

### Repository layout

- Repo-wide files sit at the root: `global.json`, `nuget.config`, `.config/dotnet-tools.json`, `.gitignore` and the `.slnx` solution.
- The game project sits directly in `src/` (no per-project subfolder), and `tests/` holds the test projects, and `tools/` holds scripts that generate assets and the programs publishing runs.
- `docs/` holds what people read, including `lore/` and `making-of/`.
- Screens are `IScene` classes in `src/Scenes/`. `src/Data/` loads `AppData`.

### Startup

- A game starts with the Shovelchick Games intro (`Game/SGIntro/`), then the Dungine splash (`Dungine/`), then its title screen. `Game/Flow.json` lists this order.
- The intros and the title screen show in a window of a fixed size that cannot be resized (`Game/Game.json`; 1000×700 here). It becomes resizable when play begins, and opens at 1280×720 here, the board's own size (`designWidth` and `designHeight` in `GameBoard/GameBoard.json`), which is also the smallest it can be; it can then be resized, but always keeps that shape (the window is held to the board's ratio while its edges and corners are dragged, and it is never larger than the largest window of that ratio that fits the desktop), so the board fills it with no bars. Maximizing gives that largest window, centred. Black bars appear only in full screen (F11, `fullScreen` in `Game/Input.json`) on a display of another shape, where the board is centred at its own ratio.
- Either intro can be skipped with a click or the skip keys and buttons in `Game/Input.json`.
- The game asks before it ends something: Esc during a match asks whether to forfeit and return to the title screen (`Game/Flow.json` gives the board the question `forfeit`, whose `onConfirm` in `Game/Dialog.json` is `ReturnToTitle`), and on the title screen Esc or the window's Close button asks whether to exit (`exit`, `onConfirm` `ExitGame`). The words, buttons and look are in `Game/Dialog.json` and the keys that answer (`confirm`, `cancel`) in `Game/Input.json`. Elsewhere, such as in the intros, quit and Close end the game at once.
- The Dungine splash is `DungineIntroScene`, played inside the game window from `Dungine/Dungine.json`: JPEG frames in a ZIP and a WAV soundtrack, extracted from `Dungine-Intro.mp4`. The MP4 stays in the repository but is left out of `AppData.pak`. Its sound pauses while the window is in the background.

### AppData-first design

The game is defined by [`src/AppData/`](../../src/AppData/README.md); the source code is the engine that makes it work.

- Put configuration, rules, lists, tuning values, text, colours and images in `AppData/`, as JSON wherever the content is data. Keep source files for code and logic.
- When adding a feature, define its data first and have the code read it. Do not hard-code values that change what the game is.
- A missing or misspelled setting is an error that names the file.
- Files that set up the game as a whole sit in `Game/` (`Game.json`, `Input.json`, `Flow.json`, `Pak.json`, `Fonts/`, `SGIntro/`, `TitleScreen/`). Other screens have their own folders with their settings and images (`Dungine/`, `GameBoard/`).
- Heroes, villains and other named characters go in `Actor/<Name>/`. Monsters go in `Mob/<Type>/`.
- List new files and folders in `src/AppData/README.md`.
- Publishing makes a self-contained executable and `AppData.pak`, a zip of `AppData/`, beside it. `AppData/` keeps art at full size; `tools/PakImages` applies `AppData/Game/Pak.json` to the packed copy only: its `exclude` list leaves files out (images the game does not use yet, such as the front and side views) and its `resize` list shrinks images. `AppData/` is not embedded in the executable.
- The first time it runs, a published game unpacks `AppData.pak` to `AppData/` beside itself; it reads that folder and never writes to it again.

### Naming

- Folders are PascalCase.
- JSON property names are camelCase. Colours are `#RRGGBB`, times are in seconds and names ending in `Fraction` are parts of 1.
- A character or mob folder holds a data file with the folder's name (`Mob/Rats/Rats.json`) and images named `<Name>-<View>.png` (`SirRoderick-Portrait.png`; views so far are `Portrait`, `FrontView` and `SideView`).
- A mob owns its cards: they are listed under `cards` in its own data file, next to its `deck` (`Mob/Rats/Rats.json`). They join the library with the sets in `Set/<Name>/`, and a card id must be unique across all of them. Sets in `Set/` are for cards that no one mob owns.
- On the game board the top half of the field is "The Opponent" and the bottom half is "The Player". Use those names in docs and comments.
- Every set lives in its own folder, `Set/<Name>/<Name>.json` (`Set/TheRogue/TheRogue.json`), which also holds the set's art, and has a set `name` ("The Rogue") and a `code` of four capital letters or digits (`RGUE`), then an optional `icon` (an image in the set's folder, drawn at the right of a full card's type bar; the frame images carry no set symbol of their own) and its `cards`. A card's art is a PNG named for its id in the set's folder (`Set/Alpha/ALPH-Erupt_the_Torrent.png`), drawn in the frame's picture window. A card's `id` is `CODE-Card_Name`: the code, a hyphen, and the card name with spaces as underscores (`DRGN-Flint_Urchin`). The id may be used once, so the same card name can sit in two sets.
- **A card name is one card in every set, as in Magic: the Gathering.** Reprints must have the same color, type, cost, numbers and abilities; only art, frames, flavor text and other looks may differ by set. The loader fails, naming the file and the field, when same-named cards differ in gameplay.
- A card can name a `color` in its JSON. A coloured card is drawn on that colour's frame (`Card/Frames/<Colour>.png`), with its words placed by `Card/Frames.json`; a card with no colour keeps the plain look.
- Card types are Creature, Interrupt, Ritual, Charm and Relic (`"type": "Interrupt"`, `"Ritual"`, `"Charm"`, `"Relic"`; a creature has no `type`). An interrupt can be cast at any time and goes on a stack that resolves newest first; a ritual is cast on its caster's own turn. Charm and Relic are permanents that stay on the board; their rules are not set yet, so no card may have either type. A ritual or interrupt has exactly one effect: `damage`, `defenseBonus`, `heal`, `draw` or `mana`. The label each type shows on a card frame is `frameCreature`, `frameInterrupt`, `frameRitual`, `frameCharm` or `frameRelic` in `GameBoard/GameBoard.json`; a new type needs its name in `CardType` and its label there.
- Card rarities are Common, Uncommon, Rare and Epic, listed from the most common to the rarest in `Card/Rarities.json`; add a rarity there to add one. A card's optional `"rarity"` must name one of them, or loading fails naming the card's file. The hand's sort by Rarity follows that order; a card without a rarity sorts before every rarity. The set icon on a card with a rarity is painted in that rarity's colour, outline, gradient and glow from the same file (Common charcoal with a light outline, Uncommon silver, Rare gold, Epic ember orange with a slight glow); a card without a rarity shows the icon as it is.
- Data files are PascalCase, named after the screen or thing they describe (`Game.json`, `TitleScreen.json`, `TitleScreenArt.json`, `SirRoderick.json`). Match the case exactly in code, because macOS and Linux file systems can be case-sensitive.
- The hero of *The Knight* is Sir Roderick. Always spell it "Sir Roderick".
- Mordenhalden's former apprentice is spelled "Shagobeth".
- The version lives in `src/TheLichKing.csproj`, `src/app.manifest` and `src/ProjectInfo.cs`; change all three together.

### File header stamps

- A file that starts with the two lines `// YYMMDD_code` and `// YYMMDD_documentation` (a date as year, month, day, such as `261203`) carries them for its last change. When you modify its code, set the `_code` date to today; when you modify its documentation (comments and doc comments), set the `_documentation` date to today. Change a line only for that kind of change.
- Give both lines, dated today, to every new file you create. In a file that cannot take `//` comments, such as Markdown, write them as `<!-- YYMMDD_code -->` and `<!-- YYMMDD_documentation -->`.

### Making-of journal

- Follow [`docs/making-of/README.md`](../../docs/making-of/README.md): one numbered, dated chapter for each meaningful step, never renumbered, honest about what was verified. When your work changes the game (features, setup, tooling, notable decisions or problems), add the chapter as part of the task, not afterwards. Use the template and conventions in that README, put images or attachments in `docs/making-of/assets/<chapter>/`, and add the chapter to the index table.
- End each game with a "What carries forward" chapter: the code, data formats, conventions and lessons the next game should take, and what it should leave behind.

### Shared code

Each game currently holds its own code. If a later game needs much of the same code (such as the scene system, the `AppData` loader or the studio intro), it may move into a common engine library in its own repository. Do that when a second game actually needs it, not before.
