# The Lich King

*The Lich King* is a one-player card battle from Shovelchick Games. You play Shagobeth, with a deck of forty purple cards from the Beta set, against Zombies, Rats and Bats in turn.

It is the fifth game in a series that began with *The Knight*, and it builds on the engine and content of *The Dragon*. It adds rarities, a second set (Beta) with card art, the card types Interrupt and Ritual as set out in data, and a board that keeps its shape.

## Status

- **Version 1.0.0.0.** See the [changelog](docs/CHANGELOG.md) and the [release notes](docs/rn/rn1.0.md).
- **Built, tested and published on macOS (arm64).** The build, the 89 tests and a Release publish succeed there.
- **Windows is partly checked.** The quit questions were checked on Windows 11 ([making-of 012](docs/making-of/012-sort-control-and-questions.md)). The rest of the game has not been run on Windows.
- **Not played on screen since the last review changes.** See the [known issues](docs/KNOWN-ISSUES.md) before relying on any part of the board.
- **No release is tagged in this repository yet**, so the way to play is to build it from source.

## Build from source

You need the .NET SDK 11.0.100 or a later 11.0 feature band. `global.json` allows preview SDKs, which is what the project was built with. Run these from the repository root:

```sh
dotnet build TheLichKing.slnx
dotnet test TheLichKing.slnx
dotnet publish src/TheLichKing.csproj -c Release
```

The publish output is in `src/bin/Release/net11.0/<runtime>/publish/`: the game's executable and `AppData.pak`. The first time the game runs, it unpacks `AppData.pak` to an `AppData` folder beside the executable. Delete that folder to get the original files back, or after an update.

Package versions are pinned, and each project commits a `packages.lock.json`. A CI build can restore only what the lock files say with `-p:ContinuousIntegrationBuild=true`.

## Controls

| Action | Input |
| --- | --- |
| Skip an intro | Click, Space, Enter, or Start on a gamepad |
| Bring up the Play button early, then press it | Click |
| Cast a card | Drag it from your hand to a slot |
| End your turn and start combat | Click **End Turn** |
| Raise a card in hand | Hover over it |
| Enlarge a card | Right-click it |
| Sort your hand | Click the sort name; click the arrow to flip its direction |
| Ask to forfeit (in a match) or to exit (on the title screen) | Esc |
| Full screen, once play has begun | F11 |

The [manual](docs/man/README.md) describes how to play, including the turn, interrupts and the gamepad keys.

## Documentation

- [Manual](docs/man/README.md): how to play.
- [Changelog](docs/CHANGELOG.md) and [release notes](docs/rn/rn1.0.md).
- [Known issues](docs/KNOWN-ISSUES.md) and [roadmap](docs/ROADMAP.md).
- [FAQ](docs/FAQ.md) and [troubleshooting](docs/TROUBLESHOOTING.md).
- [`src/AppData/`](src/AppData/README.md): every file and setting in the game's data.
- [Lore](docs/lore/Carried-Over.md) and [making-of](docs/making-of/README.md): the story of how the game was made.

## Project layout

- `src/`: the game's engine (C#, .NET 11). Its own notes are in [`src/README.md`](src/README.md).
- `src/AppData/`: everything that defines the game, as data: rules, sets, characters, board layout, text and images.
- `tests/`: the test project, which runs without a window.
- `tools/`: `PakImages`, which shrinks the images that go into `AppData.pak`, and scripts that generate art.
- `docs/`: the manual, the changelog and the other documents above.

## License and credits

*The Lich King* is licensed under the [Apache License, Version 2.0](LICENSE). Third-party fonts and packages are listed in [Notices](docs/NOTICES.md).

Made by Shovelchick Games. The series' engine and early content come from *The Dragon*, and the game is built on MonoGame.
