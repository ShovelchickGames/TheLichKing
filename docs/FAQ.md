# The Lich King: Frequently Asked Questions

**What is this game?** A one-player card battle in a series of games, each built on the last. *The Lich King* is the fifth, after *The Knight*, *The Wizard*, *The Rogue* and *The Dragon*. See the [manual](man/README.md).

**Which platforms does it run on?** It is a MonoGame DesktopGL game for .NET 11. It is built and published on macOS (arm64) and is meant for Windows as well; see [Known issues](KNOWN-ISSUES.md) for what has been checked where.

**Where do I change card values, layout or colours?** In `src/AppData/` (the `AppData` folder beside a published game). Everything that defines the game is data there, and its [README](../src/AppData/README.md) lists every file and setting.

**Why does my change to `AppData` not show in a published game?** A published game unpacks `AppData.pak` to an `AppData` folder the first time it runs and never rewrites it. Edit that folder, or delete it to get the packed files back.

**Why does an error mention another version of the game?** The `AppData` folder was unpacked by a different version of the game, and a data error is shown with that note. Delete the folder to unpack the files that belong to this version.

**Why does the game stop with an error that names a file?** A setting in that file is missing, misspelled or out of range. Fix the file at the line named, or delete the `AppData` folder to get the original files back.

**How do I add a card?** Give it a line in a set in `Set/` (or, for a mob, under `cards` in the mob's own file) with an id of `CODE-Card_Name`, and then give it copies in a deck. A card may name a `color` and, for a creature, a `subtype`.

**How do I add a set?** Make a folder `Set/<Name>/` with a `<Name>.json` of the same shape as the others. It is read automatically, and its set code must be different from the others'.

**How do I add art to a card?** Put a PNG named for the card's id (for example `ALPH-Erupt_the_Torrent.png`) in its set's folder. A full card shows it in the picture window; a card with no picture leaves the window empty.

**How do I give a set an icon?** Put an image in the set's folder and name it in the set's JSON, `"icon": "Icon.png"`.

**How do I give a card a rarity?** Add `"rarity"` to the card, naming one listed in `Card/Rarities.json` (Common, Uncommon, Rare or Epic). A card with no rarity has no coloured icon and sorts first in the Rarity sort.

**Why does the Rarity sort put some cards first?** Cards with no rarity sort before every rarity. Only the Beta set has rarities so far.

**Why are cards in my hand shown without pictures?** To make their words larger and easier to read at a glance. Hover over a card, or right-click it, to see the whole card.

**Why is the cost circle dark red?** The card cannot be played right now.

**Why does the computer never cast interrupts?** It is not built to yet; it discards them first. See [Known issues](KNOWN-ISSUES.md).

**What does Esc do?** On the board, Esc asks whether to forfeit the match. On the title screen, it asks whether to exit. If an enlarged card is showing, Esc puts it away first.

**Why does the Close button end the game during a match without asking?** On the board, the question belongs to Esc alone, so Close ends the game at once. This is a known limit; see [Known issues](KNOWN-ISSUES.md).

**Who made the fonts and the art?** See [Notices](NOTICES.md) and the [making-of](making-of/README.md).
