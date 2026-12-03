<!-- 261203_code -->
<!-- 261203_documentation -->

# 008: Larger rules text on large cards

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rendering

## The goal

Make the rules text easier to read on a hovered card and on a card enlarged with a right click.

## What we did

- `Card/Frames.json` has a new `largeRules`: a `scale` of 1.3 and a `lastBaseline` of 340. On a hovered or enlarged card the rules text and the distance between its lines are multiplied by the scale, so the text goes from 11 to 14.3 frame units.
- The text is laid out again at the larger size, so it wraps correctly, including short of the notch in the frame's lower right corner. If it would reach below `lastBaseline`, the board tries smaller sizes in steps of 0.05 until it fits, down to the usual size. A longer rules text than today's one-line ones still fits, and the largest size leaves room for at least two lines.
- Only hovered and enlarged cards change; cards on the board and in the hand are as they were.
- Both numbers are data, so the size can be tuned without touching code.

## Decisions and trade-offs

- **Decision:** one scale for both kinds of large card, since they are the same frame at similar sizes. They can be split later if they need different amounts.
- **Decision:** the text shrinks to fit rather than being cut, so no rule is ever lost; only the compact hand card cuts rules with an ellipsis.

## Verification

On Windows 11: Release build with no warnings; 68 of 68 tests pass (one new: the scale is above 1, and two lines at the largest size fit above the lowest line, which is inside the frame).

Not checked on screen: a hovered or enlarged card. Reaching one needs a mouse hover or a right click, and I did not send input to other windows. Every rules text in the shipped data is one short line, so none was tested at its limit; the fit logic was checked by reading, not by a long text.

## What's next

Look at a hovered and an enlarged card, and tune `scale` if 1.3 is too much or too little.
