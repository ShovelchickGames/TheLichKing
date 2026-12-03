<!-- 261203_code -->
<!-- 261203_documentation -->

# 016: Telling one copy of a card from another

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rules

## The goal

Every copy of a card in a deck is the same `CardDefinition` object. An interrupt waiting on the stack checked that its target was still there by comparing object references, so a different copy of the same card cast into the same slot would have counted as the same creature. Nothing can be cast between two stack resolutions today, so it never showed, but a rule change could have exposed it.

## What we did

- Each creature cast onto the board is given a number, unique in the game, kept per slot (`PlayerState.Occupants`, zero for an empty slot, cleared when the creature is discarded).
- A stacked interrupt records its target's number (`StackItem.TargetOccupant`). When it resolves, it fizzles unless that number is still in that slot.
- The test `AnInterruptDoesNotHitALaterCopyOfItsTarget` puts the very same card object back in the slot and checks the interrupt fizzles.

## Decisions and trade-offs

- **Decision:** a number per slot occupant, not a separate object per card copy. The board and the data code keep using `CardDefinition` as they do now, and the rules engine gets the identity it needs.
- **Trade-off:** the identity is of a creature on the board, not of a card in a hand or deck; nothing needs the latter yet.

## Verification

`dotnet build` has 0 warnings and 0 errors; `dotnet test` passes 87 of 87 (one new). I did not run the new test against the old reference check to see it fail; I reasoned that it would.

## What's next

If cards ever need to be tracked off the board (a returned creature, a spell aimed at a card in a pile), give each card in a deck its own number the same way.
