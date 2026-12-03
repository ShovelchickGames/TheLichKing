<!-- 261203_code -->
<!-- 261203_documentation -->

# 004: The official rarities

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** gameplay, content

## The goal

Give *The Lich King* its own card rarities: Common, Uncommon, Rare and Epic, with more to come as development continues.

## What we did

- The rarities are a list in data, `Card/Rarities.json`, from the most common to the rarest. Adding a rarity is adding a name to that list, which is the only place they are defined.
- A card may now have a `rarity` in its JSON. It is optional, and no card has one yet: the inherited cards carried no rarity values, so there was nothing to map. When a card names a rarity that is not in the list, loading fails with an error that names the card's file and the rarities the list has.
- The hand's sort control already had a `Rarity` key that could never separate two cards. It now sorts by a card's place in the list, so rarer cards come later; a card without a rarity comes before every rarity.
- Documented in `AppData/README.md`, the series conventions and `docs/lore/Carried-Over.md`.

## Decisions and trade-offs

- **Decision:** Epic follows Rare, and is the rarest. The owner first listed Legendary as well, then removed it for now, so the list is Common, Uncommon, Rare and Epic. Adding another rarity later is adding a name to `Card/Rarities.json`.
- **Decision:** the rarity is a name checked against the list, not an enum in code, so a new rarity needs no code change.
- **Decision:** the rarities are not shown on a card yet, and none was assigned to any card; both are the owner's to say.

## Verification

On Windows 11: Release build with no warnings; 64 of 64 tests pass (one new: the shipped list has the four rarities in order, a card naming one loads, and a card naming one that is not listed is refused, naming its file).

Not checked: sorting the hand by Rarity on screen (no card has a rarity), and macOS.

## What's next

Assigning rarities to cards, and how a card shows its rarity, when the owner decides.
