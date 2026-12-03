<!-- 261203_code -->
<!-- 261203_documentation -->

# 010: The window keeps its shape

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rendering

## The goal

However the player resizes the window, it stays in the board's 16:9 shape (1280×720), with no black bars. Black bars belong only to full screen on a display of another shape.

## What we did

- **Dragging an edge or corner.** On Windows the window's rectangle is corrected as it is dragged (a `WM_SIZING` hook in `WindowLimits.LockAspect`), so the window holds its shape the whole time, with no flash of bars. Everywhere, the old rule is back as well: when the game sees a new size, `KeepPlayWindowAspect` gives it the nearest size of the right shape, following whichever side the player moved more, within the smallest and largest sizes.
- **The largest window.** It is the biggest window of the board's shape that fits the desktop less the task bar and the window's own title bar and borders (`WindowShape.LargestFit`, `WindowLimits.DesktopClientSize`). It is also the most the player can drag to.
- **Maximize.** The window is brought back to a normal window at that largest size, in the middle of the desktop (`FitMaximizedWindow`). It is no longer in the system's maximized state, so moving it by its title bar moves it, and does not snap it back to a smaller size as dragging a maximized window does.
- **Full screen (F11)** lifts the largest size and comes back to the window as it was. It is the one place bars appear, on a display of another shape.
- The smallest size is the board's size, 1280×720, as chosen in chapter 009.
- **A fix after the first try.** With the real Maximize button the board came out in the lower left of the window. The window had the right size, but the drawing area stayed at its old size, because the game did not hear of the size change in time. `KeepDrawingAreaOnWindow` now makes the drawing area the window's size on every update if they differ, so any way of changing the window's size ends with the board filling it.

## Decisions and trade-offs

- **Decision:** maximize means "the largest window of the board's shape that fits", centred, rather than the whole work area, because the owner wants no bars at any size. On an ultrawide desktop this leaves empty desktop to the sides; F11 is the way to use the whole screen.
- **Decision:** the drag is held to the shape by the system on Windows and corrected afterwards elsewhere, because only Windows lets a program change the rectangle while it is being dragged.

## Verification

On Windows 11 with a 3440×1440 display, from a fresh `win-x64` publish started on the board and driven only with window calls: it opened at 1280×720; a simulated drag of every edge and corner came out in the right shape each time (client ratios from 1.7769 to 1.7789, the difference being whole pixels); asking for 1500×800 gave 1484×835; maximizing gave a normal, unmaximized 2405×1353 window centred on the desktop with the table colour on every edge of a picture of the window alone; and moving it twice left its size unchanged. The build is clean and 70 of 70 tests pass (one new: the largest window for an ultrawide, a tall and an exact desktop).

The first version of this check missed the lower-left board: it only looked at the colour of the edge pixels, which is the table colour whether or not the board is there, and it used a different call than the button. The check now sends the message the Maximize button sends (`WM_SYSCOMMAND` with `SC_MAXIMIZE`) and looks at the picture: from a fresh publish the window opened at 1280×720; after the message it was an unmaximized 2405×1353 window centred on the desktop with the portraits, slots and hand filling it from corner to corner; the same after a resize first; and moving it afterwards left its size unchanged.

Not checked: a real mouse drag (no input was sent to other windows), macOS (the drag is corrected after the fact there, as in *The Dragon*), and a desktop smaller than 1280×720.

## What's next

Try dragging the edges and corners, maximizing, and F11 on the ultrawide.
