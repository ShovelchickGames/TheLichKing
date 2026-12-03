<!-- 261203_code -->
<!-- 261203_documentation -->

# 005: The Beta set

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** data

## The goal

Make a set, "Beta" (`BETA`), from `tmp/LEB.json` (Magic's Beta): new names, Black cards as Purple, and no lands.

## What we did

- **Beta is a reprint of Alpha.** Under the series rule a card name is one card in every set, so a Beta card that is a card of Alpha reuses its name and numbers, with only the id changed to `BETA-Card_Name`. Alpha was made from Magic's Alpha with its cards in the file's order and no record of which Magic card became which name, so the cards are matched by place: the 277 non-land cards of `LEB.json`, in the file's order, minus the one card Beta adds, line up one for one with Alpha's 276. `tools/make-beta-set.ps1` makes the match and refuses to continue if a card's color, type or cost differs from the Alpha card in its place; none did.
- **276 cards reuse Alpha's names and 1 has a new name.** The new card is Beta's own Circle of Protection: Black, a White ritual of cost 2. It is named "Ward the Eclipse" (checked against every name in every set and in `LEB.json`) and shields a creature for 3, the way Alpha's other White cost-2 shield does. The effect is an addition of ours, as in Alpha.
- **Black is Purple.** Alpha already carried that over. Beta has 46 purple cards; no card in Beta is black.
- **No lands.** The 25 lands of `LEB.json` (basic and non-basic) are left out, so Beta holds 277 cards.
- **Rarities.** Every card has one, taken from Magic's: common, uncommon and rare became Common, Uncommon and Rare. Beta has no cards of a rarer kind, so none had to be fitted: 75 Common, 95 Uncommon and 107 Rare. Alpha's cards have no rarity yet.
- **Icon.** `Set/Beta/Icon.png` is a placeholder hexagon in the colour of the other sets' placeholders (`tools/make-beta-icon.ps1`).
- **Art.** None. The art lives in each set's folder, named by card id, and no art was made for `BETA-` ids; the game draws a Beta card without a picture until some exists. Alpha's art was not copied under the new ids, since a reprint may get art of its own.
- The loader already checks that same-named cards play the same, so it now checks every Beta card against Alpha. The shipped library is 1043 cards.

## Decisions and trade-offs

- **Decision:** match by place, with a check on color, type and cost, because nothing records Alpha's Magic names. The check is strong (all 276 agree) but would not catch two cards of identical color, type and cost swapped, so a reprint could carry the other one's name and effect.
- **Decision:** Beta's rarity is on the Beta cards only; Alpha's cards stay without one.
- **Decision:** no art copied, so no duplicate files and nothing in the way of new art.

## Verification

On Windows 11: Release build with no warnings; 65 of 65 tests pass (one new: Beta's name, code, ids and count, that every Alpha card is in Beta with the same numbers, the one new card, the rarities, and the icon; the Alpha test now lets Beta share its names). A fresh `win-x64` publish loaded the game with all three of these sets.

Not checked: a Beta card on screen (no deck uses Beta yet), and macOS. `tmp/LEB.json` is a scratch file of 0.8 MB and is not in `.gitignore`.

## What's next

Art for Beta, rarities for the older sets, and a deck that uses Beta, when the owner decides.
