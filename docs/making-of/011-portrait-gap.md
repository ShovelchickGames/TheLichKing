<!-- 261203_code -->
<!-- 261203_documentation -->

# 011: The opponent's life counter and the player's mana counter stop touching

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rendering

## The goal

The opponent's life counter (below its portrait) and the player's mana counter (above the player's portrait) touched. They had not before.

## What we did

- **The cause.** The opponent's portrait is placed from the top edge of the drawn area, with the corner margin (14) added. In *The Dragon*, and here until chapter 009, the window (1200×700) was a little squarer than the board (1280×720), so the drawn area reached about 14 design pixels above the board's top edge, and the opponent's portrait sat 14 pixels higher than the layout numbers say. Chapters 009 and 010 made the window the board's own shape, so that spare 14 pixels went away, and the opponent's portrait moved down by 14, to the player's counter. The player's portrait did not move, because it is placed from its row of slots, which is placed from the board's own height. The Shagobeth portrait, the draw-order fix and the hand's clamping did not affect it.
- **The fix.** The opponent's top spacing is now its own number, `style.panel.topMargin` in `GameBoard/GameBoard.json`, set to 0, which is the 14 pixels of corner margin less the 14 pixels the old window gave. The opponent's portrait is back where it was in *The Dragon*, and the gap to the player's counter is as it was. The left corner margin (`cornerMargin`) is unchanged.

## Decisions and trade-offs

- **Decision:** put the top spacing in data rather than in code, because the old spacing was an accident of the window's shape that this chapter turns into a number the owner can tune.
- **Trade-off:** the opponent's name now sits about 10 pixels below the top edge of the window (its inset), where it sat 10 pixels below the top in the old window too.

## Verification

On Windows 11: Release build with no warnings; 70 of 70 tests pass. A picture of the game window alone, from a fresh publish at 1280×720, put beside one from before the fix: the counters, which were a few pixels apart, are now about 13 apart, and the opponent's name is not clipped.

## What's next

If the gap should be larger or smaller, `topMargin` is the number to change.
