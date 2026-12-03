# The Lich King: Notices

The Lich King is licensed under the Apache License, Version 2.0 (see `LICENSE`). It uses the following third-party material. This list was written from the repository's files and has not been audited.

## Fonts (in `src/AppData/Game/Fonts/`)

- **Emberkeep Sans** (`EmberkeepSans-Regular.ttf`, `EmberkeepSans-Bold.ttf`, `EmberkeepSans-OFL.txt`): under the SIL Open Font License, Version 1.1; the licence text is beside the fonts. It is used for the board, the Mana numbers and the cards. The notes of *The Dragon* say it is Liberation Sans under another family name, and that its change was made by ChatGPT; that has not been checked here.

The other fonts that came across from *The Dragon*, Liberation Sans and Inconsolata, are no longer in the game and have been removed.

## Code libraries (NuGet)

- **MonoGame.Framework.DesktopGL** (3.8.6.1): the game framework. The `mgcb` tools for MonoGame are still listed in `.config/dotnet-tools.json`, though the game no longer builds content with them.
- **StbTrueTypeSharp** (1.26.13): turns TrueType fonts into the text the game draws.

MonoGame brings in further packages (among them SDL and OpenAL bindings) that are not listed here. See each package for its licence.

## Art and sound

- The card frames, set icons, card art, portraits and the card rarity icons are in `src/AppData/`. They are the owner's files; their sources were not checked for this list.
- The Shovelchick Games intro (`src/AppData/Game/SGIntro/`) and the Dungine splash (`src/AppData/Dungine/`, its frames and sound) came from *The Dragon*; their sources were not checked for this list.

## Licence notices beside the executable

The licence texts of the fonts ship inside `AppData.pak`, not beside the executable. Licence notices are not yet shipped beside the executable.
