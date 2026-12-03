<!-- 261203_code -->
<!-- 261203_documentation -->

# 009: No black bars when the board opens

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rendering

## The goal

Find out why the board showed black bars at the top and bottom when it opened, and remove them.

## What we did

- **The cause.** The board is drawn on a 1280×720 area (`designWidth` and `designHeight` in `GameBoard/GameBoard.json`), a 16:9 shape. The window it opened in was 1200×700 (`windowWidth` and `windowHeight` in `Game/Game.json`), a slightly squarer shape. A window of another shape than the board gets the board at its own ratio, centred, so the 1200×700 window drew the board at 1200×675 with 12 or 13 pixels of black above and below. Before the black bars were added (chapter 002) the table colours simply filled the spare room, so the mismatch did not show. Chapter 002 took the board's ratio to be 1200×700, which was wrong; it is 1280×720.
- **The fix.** The window the board opens in is now 1280×720, the board's own size. `Game/Game.json` has `windowWidth` 1280 and `windowHeight` 720. The smallest size is now 1280×720 as well (`minWindowWidth` and `minWindowHeight`), so the window is never smaller than the board and the two have the same shape at the smallest size. The owner chose this over laying the board out at 1200×700, which would have meant moving every board number, or keeping the table colour fill in the gap.
- A new test checks that the opening window and the smallest window are the board's size, so they cannot drift apart again without the test saying so.

## Decisions and trade-offs

- **Decision:** change the window to match the board, not the board to match the window, because the board's 1280×720 layout is what everything on it is placed against.
- **Decision:** the board stays at 1280×720, as in *The Dragon*, and the 1200×700 opening and minimum sizes of the first spec give way to it.
- **Trade-off:** the window is a little bigger on opening and at its smallest (1280×720 rather than 1200×700). It still fits a 1366×768 screen, but not a display with less than 1280×720 usable, where the desktop size wins over the minimum. Chapter 010 later made every resized window keep that shape too, so bars now appear only in full screen.

## Verification

On Windows 11: Release build with no warnings; 69 of 69 tests pass (one new: the opening and smallest windows are the board's size). From a fresh `win-x64` publish, the board's first window had a client area of 1280×720, and a picture of the game window alone showed the table colour on every edge, with no black row at the top or bottom. The check started the game on the board; the intros and title screen keep their own 1000×700 window.

Not checked: macOS.

## What's next

Nothing planned.
