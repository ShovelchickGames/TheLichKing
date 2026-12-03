<!-- 261203_code -->
<!-- 261203_documentation -->

# 018: Bounding the font's memory

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rendering, performance

## The goal

`UiFont` draws letters from images made at the size the text really is on screen, one set per size. Dragging a window edge changes the scale every frame, so every text size is asked for at a new scale each time. A review worried that each new size took a 1 MB image and that old sizes were only freed after three seconds, so a long drag could use a lot of memory. This was never measured.

## What we did

- **Smaller images for smaller text.** A letter image is now about eight times the text's pixel size across, rounded up to a power of two, between 64 and 512 (it was always 512, 1 MB). Text of 16 pixels takes a 128-pixel image (64 KB). If a page fills, another of the same size is added.
- **A hard limit on sizes kept.** As before, past 16 sizes those unused for 3 seconds are freed. Now, past 96 sizes, those unused for half a second are freed too. A size is only drawn within the frame that asked for it, so half a second is safe.

## Decisions and trade-offs

- **Decision:** bound the memory rather than measure it first, because the graphics device needs a window and could not be run in the tests or here.
- **Trade-off:** a size freed early is made again if it is drawn again, which costs a little time for its letters.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 87 of 87. Not done: no memory was measured before or after, the game was not run, and no drag-resize was tried, so the saving is only reasoned. Please drag the board's edge for a while and watch the game's memory; also check that small text, such as card rules, is not clipped or missing.

## What's next

If memory still climbs during a drag, cap the sizes further or snap sizes to coarser steps (`StepsPerPixel` is 8) while resizing.
