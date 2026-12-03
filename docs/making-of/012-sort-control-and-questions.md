<!-- 261203_code -->
<!-- 261203_documentation -->

# 012: A smooth sort arrow, a closer sort button, and questions before leaving

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rendering, gameplay

## The goal

Four changes the owner asked for: smooth the jagged sort arrow; left-justify the sort button and put it just left of the arrow; ask before giving up a match with Esc; ask before leaving the game from the title screen with Esc or the window's Close button.

## What we did

- **The sort arrow** was drawn as rows of one-pixel lines, so its sloping sides were stepped. It is now a picture of a triangle drawn large with smooth edges (an 8-by-8 grid of samples in each pixel), with smaller copies of itself so it stays smooth at any size, and drawn flipped when the sort is descending.
- **The sort button** keeps its name left-justified and its left edge where the widest name would start, so it does not shuffle as the name changes. The arrow now follows the name directly (`handSortButton.gap` is 2 design pixels), where before it sat at a fixed place past the widest name. The arrow therefore moves a little as the name changes length.
- **Questions.** `ConfirmDialog` draws a question over the game: the screen darkened, a box, the question and two buttons. The words, button labels and the look are in the new `Game/Dialog.json`, and the keys that answer it are `confirm` (Enter, Y, gamepad A) and `cancel` (Esc, N, gamepad B or Back) in `Game/Input.json`. Clicking a button also answers. The scene behind waits while a question is open.
- **Esc during a match** asks to forfeit. Yes returns to the title screen: the board is dropped, and the window goes back to its fixed 1000×700 size in the middle of the desktop, leaving full screen if it was in it. Play on the title brings the board back as a new match in the 16:9 window. Esc still closes an enlarged card first.
- **On the title screen** Esc or the window's Close button asks whether to exit. Close, and Alt+F4, are held by the game (`WindowLimits.HoldCloseRequests`) so that SDL does not end the game before the question is asked. In the intros and on the board, Close and Esc work as before.

## Decisions and trade-offs

- **Decision:** the questions are one reusable piece drawn by the game, not by each scene, so a later question needs only an entry in `Game/Dialog.json` and a scene that names it.
- **Decision:** the window's Close button asks only on the title screen, as asked. During a match it ends the game at once, as before; say if it should ask to forfeit too.
- **Trade-off:** with the arrow following the name, it moves when the name's length changes.

## Verification

On Windows 11 from a fresh `win-x64` publish, with only messages posted to the game's own window (the game was brought to the front; nothing was sent to other windows): on the title screen, the Close message opened "Exit the game?" and left the game running; N closed it; Close then Enter ended the game. On the board, Esc opened the forfeit question over a darkened board; Esc closed it; Esc and Enter put the 1000×700 title screen back in a window that cannot be resized; Space then brought the board back at 1280×720, resizable again. A picture of the sort control shows the arrow smooth and just after the name. The build is clean and 71 of 71 tests pass (one new: both questions and the answering keys are in data).

For the test only, the copy of the title screen in the scratch folder accepted Space for Play, because a click cannot be posted to the game reliably; the repository's title screen is unchanged. Not checked: clicking the question's buttons with a mouse, the gamepad answers, macOS (the Close button is held with the same SDL call).

## What's next

Say whether Close during a match should also ask, and look at the dialog's size and colours.
