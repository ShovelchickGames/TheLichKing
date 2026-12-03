<!-- 261203_code -->
<!-- 261203_documentation -->

# 017: Fewer file reads

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** performance

## The goal

Two things were read from disk more than they needed to be: every set and mob file, once for each side's deck, and a spell's effect file, on every cast.

## What we did

- `GameData.LoadDeck` takes the library of cards as an optional argument. Starting a match reads the sets and mobs once and gives the result to both decks (two reads before, one now).
- The board keeps the spell effects it has read, by file, for the length of one match. The cache is emptied when the next match starts.

## Decisions and trade-offs

- **Decision:** the caches last one match, not the whole run, because the game reads its data files again for each match so that edits show up in the next one. A longer cache would have broken that.
- **Trade-off:** editing an effect file in the middle of a match does not show until the next match.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 87 of 87. The game was not run and the saving was not measured; no test checks that a file is read only once.

## What's next

`LoadSetIcons` and `LoadCardArt` also scan the set folders when the board opens; they run once per run, so they were left alone.
