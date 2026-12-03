<!-- 261203_code -->
<!-- 261203_documentation -->

# 013: Fixes from a code review

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** gameplay, tooling, data

## The goal

A review of the whole project found nine things worth fixing. None broke the game as shipped; most were edges that a change to the data would hit.

## What we did

1. **Sort order.** An empty `handSortButton.order` crashed the board, and an unknown key did nothing. `HandSortButtonBox.Validate` now refuses both, naming the file. The comparison moved out of `GameBoardScene` into `Rules/HandSort.cs`, so it can be tested.
2. **Stale stack origins.** `StartMatch` now clears the list of where interrupts were cast from. A resolving interrupt only uses a stored origin when the list lines up with the stack.
3. **Interrupt cost.** With `castingSpendsMana` false, an interrupt ignored its cost. It is now limited by the Mana Well, as other cards are.
4. **Computer and interrupts.** The computer still cannot cast interrupts (no shipped computer deck holds one). It now discards them first, so they do not clog its hand.
5. **Settings checks.** `GameSettings`, `DialogSettings`, `BoardSettings` (design size, sleep timings, hand size) and `SpellEffect` (flight and explosion seconds) have `Validate` methods that refuse zeros the game divides by. `Game/Dialog.json` must hold the `forfeit` and `exit` questions, checked when the dialog loads, not when it opens.
6. **Version stamp.** The first unpacking writes `AppData/AppData.version`. A data error in a published game says when the folder is from another version of the game (or from one that wrote no stamp).
7. **Frame data.** The notch coordinates, the cost-circle cover offset and the colours of the hand glow moved from code to `Card/Frames.json` (`notch`, `compact.costCoverOffset`, `glowColors`), with the values they had.
8. **Resize callback.** An exception inside the live-resize redraw, which runs in SDL's native event loop, is kept and thrown by the next `Update`, so it reaches the error box instead of ending the process.
9. **Safety net.** `Directory.Build.props` makes warnings errors; the build has none. `tests/ReviewFixTests.cs` covers the new checks, the sort, the interrupt cost, the computer's discard and the stamp.

## Decisions and trade-offs

- **Decision:** no CI workflow. The project prompt keeps us out of `.github/` except `.github/agents/`; say if you want one added.
- **Decision:** the computer discards interrupts instead of casting them. Casting them needs the board to track the computer's stack origins too, which waits for the mechanics to be settled.
- **Trade-off:** `AppData.version` is only a hint in an error message. The game still never updates an unpacked AppData.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 77 of 77 (six new). Not run: the game itself. The scene changes (items 2, 7, 8) compile and use data the tests load, but nothing was seen on screen, and the resize failure path and a published exe's stamp message were not exercised.

## What's next

Look at the new frame data on screen, and say whether the computer should cast interrupts.
