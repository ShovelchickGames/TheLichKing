<!-- 261203_code -->
<!-- 261203_documentation -->

# 025: What carries forward

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** docs

## The goal

Say what the next game in the series should take from *The Lich King*, and what it should leave behind. Nothing about the next game's own story, mobs or cards is decided here; that is the owner's to say.

## What carries forward

**Code and engine**

- The scene system (`IScene`, `SceneFlow`), the question system (`Game/Flow.json` names each screen's question, `Game/Dialog.json` says what yes does), and the `AppData` loader with its strict, file-naming errors and the version stamp.
- The pak and first-run unpack, and `WindowLimits` (the play window keeps its ratio, stays on the desktop and redraws while it is resized).
- The match rules in `src/Rules/`: the turn phases Play, Battle and End; the hand limit; interrupts on a stack with creature numbers so a later copy of a card cannot be hit; the card types Creature, Interrupt, Ritual, Charm and Relic (the last two refused until they have rules); and their tests, which run without a window.
- The board's drawing, now split: `CardRenderer` and `CardText` for cards, `BoardGeometry` for the arithmetic, `LifeChangeTracker` and `SleepIcons` for the animations, and the scene for input and pacing. The hand's fan, the phase strip, the sort control and the zoom all carry.
- `HandSort` for the hand's order, with its keys in data and each key in code.
- `UiFont`, with letter images sized to the text and the sizes kept bounded.

**Data formats and conventions**

- Everything that defines the game is in `src/AppData/`, as JSON where it is data, with every setting required and named in errors. List new files in `src/AppData/README.md`.
- `Card/Library.json` says where sets and mob cards are kept and what type of art they use; a new game can choose its own folders there.
- Sets in `Set/<Name>/<Name>.json` with a name, a four-character code, an optional `icon`, and cards with ids `CODE-Card_Name`. A card's art is `Set/<Name>/<card id>.png`. A card name is one card in every set.
- Rarities in `Card/Rarities.json`, painted on the set icon from data; a sort label for each sort key, in `text.sortLabels`.
- Text that is not game-specific (the ellipsis, the life-change words, the subtype format) is in `GameBoard.json` `text`, so a new game changes words in data.
- Build settings: MonoGame pinned, lock files committed, warnings as errors, and a README in `src/` that says what SDK to install.
- A chapter in the making-of for each meaningful step, and the lore marked Canon, Proposed or Open, where only what the owner said is Canon.

**Lessons**

- Write the documents as the code and data say they are, and check the numbers against the files: the library count, the icon count and the art were all out of date in the docs of an earlier step.
- Keep game values in `AppData` from the first version. The review found several values still in C#, and each was a number that a designer would want to change.
- A game is not verified until someone has played it. Chapter 012 was checked on screen; chapters 013 to 023 were checked by tests and a fresh publish only. Put the on-screen check in the plan for every iteration, not only the last.
- A file that a person may be editing (the lore README) is theirs; leave it alone even when the documents around it change.

## What to leave behind

- The four placeholder set icons (Alpha, Beta, The Rogue, The Dragon), until the owner replaces them.
- The destroyed count, always 0, until it has a mechanic.
- The interrupt-less computer, which discards interrupts instead of casting them.
- The Close button ending a match without a question, unless the owner wants it to ask.
- The `NETSDK1244` warning from `IncludeAllContentForSelfExtract`, until the publish mode is decided.
- The mob lore notes that stayed in *The Dragon*, until the owner decides to carry them.

## Verification

Written from the repository as it stands after chapter 024. Nothing was built for this chapter beyond what 024 records.

## What's next

*The next game in the series*, once the owner names it and sets its story, player character, opponents, colours and mechanics.
