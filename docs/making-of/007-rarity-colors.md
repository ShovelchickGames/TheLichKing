<!-- 261203_code -->
<!-- 261203_documentation -->

# 007: Rarity colors on the set icon

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** rendering, content

## The goal

Show a card's rarity on the card: its set icon drawn in the rarity's color.

## What we did

- `Card/Rarities.json` now gives each rarity a look: Common is charcoal `#2B2B2B` with a light outline, Uncommon is silver `#B8C4CC`, Rare is gold `#D4A63A`, and Epic is ember orange `#E2572B` with a slight glow. Every icon but Common's has a thin dark outline, and Uncommon and above are shaded softly from top to bottom. The file also holds the shared `outlineWidth` and `glowRadius`. Each entry has a `name`, `color`, and optional `outline`, `gradient` and `glow`.
- `RarityIcon` (in `src/RarityIcon.cs`) paints an icon from its shape: the fill with the gradient, the outline just inside the edge, and the glow outside it. The icon's own colours are ignored; only its shape counts. `GameData.LoadRarityIcon` makes and keeps one picture, with mipmaps, for each icon and rarity. The picture has a little extra room on every side for the glow, and the board draws it larger by that room, so the icon stays the same size.
- A card with no rarity, which is all of Alpha, shows its icon as it did.
- The loading code that reads `Card/Rarities.json` now returns the whole file; the sort and the check that a card names a listed rarity use the names in it.

## Decisions and trade-offs

- **Decision:** the look is data: add a rarity and its color, outline, gradient and glow in the file, with no code change.
- **Decision:** the outline is drawn inside the icon's edge and the glow outside it, so the icon never grows.

## Pictures and attachments

None saved; the check below was made from a picture composed outside the game.

## Verification

On Windows 11: Release build with no warnings; 67 of 67 tests pass (one new: the shipped colors, outlines, gradients and glow, and that a painted icon is filled, outlined at its edge, shaded, and glows only for Epic).

I looked at the icon in all four rarities, and with no rarity, on each of the six frames (White, Blue, Green, Red, Purple, Colorless), painted by the game's own code and placed where the frame puts it. They read clearly on the dark type bar of every frame. Not checked: the icon on a card in the running game (that needs a hover or a zoom, and I did not send input to other windows; a card in the match with a rarity is also needed, and the shipped decks use few), and macOS.

## What's next

Rarities on the cards of the older sets, and how a rarity might also show in words, when the owner decides.
