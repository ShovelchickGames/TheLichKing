<!-- 261203_code -->
<!-- 261203_documentation -->

# 015: Layout computed once per match

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** performance, code structure

## The goal

The board worked out the same positions many times a frame: every slot or hand card asked for `SlotsLeft()`, which asked for `ColumnX()`, which measured both portraits. The phase names were rebuilt, with an `Enum.TryParse` for each, several times a frame. The hand's spread hashed whole card records to look up what each card needs shown. All of it is in design pixels and does not change during a match.

## What we did

In `GameBoardScene`:

- `ColumnX`, `SlotsLeft`, the two slot-row tops, each side's portrait centre, the phase names and the phase strip are worked out the first time they are asked for and kept. `ForgetLayout()`, called when a match starts, clears them, since the portraits change from one opponent to the next.
- The hand's spread is kept for as long as the hand holds the same cards in the same order and the sort key is the same; the check compares card references, with no hashing. Per-card reach is cached by card id and sort key instead of by the whole `CardDefinition` record.
- A phase in `GameBoard.json` that names an unknown turn state now fails when the match starts, rather than on the first frame that draws it.

## Decisions and trade-offs

- **Decision:** lazily kept values and one reset, instead of a layout object built up front, so the code that works each value out is unchanged.
- **Trade-off:** anything added later that changes these positions during a match (a changing window does not; it scales) has to call `ForgetLayout()`.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 86 of 86. The scene needs a graphics device, so these changes have no unit test, and the game was not run: nothing measured the saving, and the board was not compared before and after. Please look at a match once, especially the hand with different sorts, and between matches (the next opponent's portrait).

## What's next

Measure a frame if the board ever feels slow; the remaining per-frame costs are the card drawing and the text.
