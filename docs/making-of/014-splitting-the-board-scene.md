<!-- 261203_code -->
<!-- 261203_documentation -->

# 014: Splitting up the board scene

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** code structure, tests

## The goal

`GameBoardScene.cs` had grown to 2,424 lines that mixed input, layout, sorting, drawing the face of a card, animation state and the campaign. The review asked for the pure parts to be pulled out so they can be read and tested on their own. Nothing about how the game looks or plays was meant to change.

## What we did

`GameBoardScene` is now 1,685 lines (the rest of the move is in new files in `src/Scenes/`, and `src/Rules/HandSort.cs` from chapter 013):

- **`CardText`** lays out the words on a card: splitting a name over two lines, wrapping rules text round the frame's notch, cutting long lines with "...", fitting large rules text, the type line and the spell summary. It is given a function that measures text instead of a font, so it needs no graphics device. `Template.Fill` (the `{name}` replacement) lives beside it.
- **`CardRenderer`** draws the face of a card: frame, art, set icon, words and numbers, plain and framed, full and compact. The three flags the scene used to switch on and off around each call (`_largeCard`, `_compactCard`, `_costBlocked`) are now one `CardLook` argument, so they cannot be left set by mistake.
- **`BoardGeometry`** holds the arithmetic that needs only numbers: how the board fits the window, converting a pointer to design pixels, the width and height of a card in hand, the fan, and how far the hand spreads.
- **`LifeChangeTracker`** notices life changes and says what shows (amount, fade, flashes). **`SleepFades`** and **`SleepIcons`** keep which creatures sleep and draw the icon.

The scene keeps what truly belongs to it: input, pacing the computer, the portraits and side panels, the phase strip, slots, the hand's motion and the end of game overlay.

## Decisions and trade-offs

- **Decision:** the moved code is the same code, changed only to take its inputs as arguments; no behaviour was rewritten. The text, geometry, life-change and sleep logic is now covered by `BoardPartsTests`.
- **Decision:** left in the scene for now: the side panels and phase strip (they lean on fonts and the portraits), and the layout that depends on them (`SlotsLeft`, `ColumnX`), which is still recomputed many times per frame. Caching it is a separate change.
- **Trade-off:** `CardRenderer` shares the scene's sprite batch and rounded shapes, so it still needs a running graphics device and has no unit tests; only the parts it calls in `CardText` do.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 86 of 86 (nine new, in `BoardPartsTests.cs`). Not run: the game itself, so the board's drawing (cards, hand, hover, zoom, sleep icons, life flashes) was not compared before and after on screen. Please look at a match, especially the hand at rest and raised, an enlarged card, a sleeping creature, and a life change.

## What's next

Look at the board once, then decide whether to move the side panels and phase strip out as well, and to cache the layout.
