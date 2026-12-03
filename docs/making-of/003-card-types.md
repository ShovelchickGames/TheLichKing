<!-- 261203_code -->
<!-- 261203_documentation -->

# 003: The official card types

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** gameplay, content

## The goal

Give *The Lich King* its own card types: Creature, Interrupt, Ritual, Charm and Relic. More will be added as development continues.

## What we did

- Interrupt is what the inherited game called an instant: it can be cast at any time, goes on the stack, and the newest one resolves first. Ritual is what it called a sorcery: cast on its caster's own turn. Creature is unchanged. The owner confirmed this mapping.
- `CardType` is now `Creature`, `Interrupt`, `Ritual`, `Charm`, `Relic`, in the owner's order. All 340 cards that had `"type": "Instant"` or `"Spell"` in `Set/*` and `Actor/Mordenhalden` now say `"Interrupt"` or `"Ritual"`. `CastInstant` and `CanCastInstant(At)` became `CastInterrupt` and `CanCastInterrupt(At)`. The tests, comments and docs use the new names (`AppData/README.md`, the series conventions, `docs/lore/Carried-Over.md`).
- The words on a card frame are data: `GameBoard/GameBoard.json` now has `frameCreature`, `frameInterrupt`, `frameRitual`, `frameCharm` and `frameRelic` ("INTERRUPT", "RITUAL" and so on).
- Charm and Relic are registered, with frame labels, but the owner has not said how they play, only that they are the board-staying types. A card that names either type is refused when the game loads, with an error naming the file and card. No card uses them.

## Decisions and trade-offs

- **Decision:** a type is a name in the `CardType` list plus a label in `GameBoard.json`. A new type needs its rules in code anyway, so only the names and labels are data; the rules for Charm and Relic are left for the owner to describe.
- **Decision:** Charm and Relic cards are refused rather than quietly acting like rituals, so a card cannot be written for rules that do not exist yet.
- **Trade-off:** the hand's "sort by type" follows the order of the type list, so it now goes Creature, Interrupt, Ritual (it was Creature, sorcery, instant).

## Verification

On Windows 11: Release build with no warnings; 63 of 63 tests pass (one new: Charm and Relic are registered and refused). A fresh `win-x64` publish ran from a copy with only the exe and pak, with the board as its first screen, and showed no error box. The published `Set/Alpha/Alpha.json` holds 184 Ritual and Interrupt cards.

Not checked: the new frame labels on a card on screen (no card has been drawn with them in a screenshot), and macOS.

## What's next

The rules for Charm and Relic, when the owner sets them; more types after that.
