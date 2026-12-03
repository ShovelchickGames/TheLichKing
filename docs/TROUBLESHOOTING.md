# The Lich King: Troubleshooting

**The game stops at start with an error box.** A missing or misspelled setting in `AppData` stops the game with a message that names the file and the line where it can. Fix that file, or delete the whole `AppData` folder beside a published game to unpack the original files again.

**The error box says the `AppData` folder is from another version.** The folder was unpacked by a different build of the game. Delete the `AppData` folder beside the executable and start the game again.

**A published game still behaves like the old version.** It unpacks `AppData.pak` only on its first run. Delete the `AppData` folder beside the executable and start the game again.

**The game says `Card/Library.json` is missing or wrong.** That file is required. It names the set folder (`Set`), the folders of those that own cards (`Mob`) and the type of card art (`.png`). Copy it from a fresh unpacking if you do not have it.

**The game says a question is not written in `Game/Dialog.json`.** A screen in `Game/Flow.json` names a question the dialog file does not have. Write the question, or remove it from `questions`.

**A set's cards are missing after updating.** Sets live in `Set/<Name>/<Name>.json`. A flat file left over in `Set/` is ignored. A set folder without a file named after the folder is skipped.

**A card has no picture.** Its art is a PNG named for its id in its set's folder, such as `Set/Alpha/ALPH-Cinder_Magmite.png`. Check the spelling and capitals exactly; macOS and Linux can be case-sensitive.

**A set icon does not appear.** The set's JSON must name the file (`"icon": "Icon.png"`), and the file must be in the set's folder. A named file that is missing stops the game with an error naming it. Only full cards show it.

**The window will not get bigger.** The board's window keeps its 16:9 shape and cannot be larger than your desktop.

**The hand seems to cover the sort controls or the slots.** The hand's height is `handShownFraction` in `GameBoard/GameBoard.json`.

**Building from source fails with a warning.** Warnings are errors in this project (`Directory.Build.props`). Fix the warning, which is usually an unused variable or an unused parameter.

**Building fails because the .NET SDK is not found.** The project uses SDK 11.0.100 with preview versions allowed (`global.json`). Install a .NET 11 preview SDK; see [the source README](../src/README.md).

**Publishing.** From the repository root, `dotnet publish src/TheLichKing.csproj -c Release` makes a single-file executable and `AppData.pak` in `src/bin/Release/net11.0/<platform>/publish/`. It prints a warning, `NETSDK1244`; see [Known issues](KNOWN-ISSUES.md).
