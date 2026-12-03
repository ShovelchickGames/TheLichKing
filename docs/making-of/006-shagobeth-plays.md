<!-- 261203_code -->
<!-- 261203_documentation -->

# 006: Shagobeth is the player

- **Date:** 2026-12-03
- **Status:** Done
- **Area:** content

## The goal

Make Shagobeth the player, in place of Abbazagorath, with a deck of purple cards from the Beta set.

## What we did

- `Match.json` now names `Actor/Shagobeth/Shagobeth.json` and its portrait as the player. Shagobeth already had a folder with a portrait, front and side views and a character file with an empty `deck`, so no art was made. His deck was filled in; nothing else in the file changed.
- Abbazagorath is out of the match but not removed: his folder, art and Alpha deck stay.
- The deck is 40 cards, the size `Rules.json` asks for, with no more than 3 of any one card (the rule allows 4; the old player deck also stopped at 3). It is 19 different Beta cards, all Purple: 26 creatures, 9 rituals and 5 interrupts, close to the old player deck's 26, 9 and 5.
- **How the cards were chosen.** Beta has 46 purple cards, 18 creatures, 21 rituals and 7 interrupts. Every purple ritual and interrupt does damage, so the spells are the efficient ones: damage 2 for cost 2 (Wither the Crow, Corrode the Ash, Smother Void, and the interrupts Hex the Grave and Rot Dirge), damage 3 for cost 3 (Drain the Ash, Blight Bier), damage 4 for cost 4 (Curse Tomb twice), and one Curse Thorn for a cheap interrupt. The creatures are the ones with the best numbers for their cost (Barrow Cultist 2/2 for 2, four 2/2 or 2/3 creatures for 3, Nether Warlock 1/4, Sable Cultist 3/3 for 4, Rotbound Cultist 4/4 for 5, Bleak Cultist 5/5 for 6), with one Midnight Carrion as an early body. Weak one-cost damage spells and the 7-cost Nether Scribe were left out, and so were the 0/1 and 1/1 creatures, apart from the one.
- The costs run from 1 to 6: 1 card at cost 1, 13 at 2, 16 at 3, 5 at 4, 3 at 5 and 2 at 6.
- The tests: a new one checks the deck (40 cards, all Beta, all Purple, at most 3 of one, a mix of creatures and interrupts, and that the portrait exists), the deck list now includes Shagobeth, and the match test expects Shagobeth as the player.

## Decisions and trade-offs

- **Decision:** the deck is mine to pick, as the owner asked for "a deck", so it is a first draft to be tuned by play. The strength of every card was judged from its numbers only.
- **Decision:** Abbazagorath stays in the repository, out of the match, rather than being deleted.

## Verification

On Windows 11: Release build with no warnings; 66 of 66 tests pass, including the computer-versus-computer match to the end with the shipped data. A fresh `win-x64` publish ran from a copy of the exe and pak alone and started on the board with Shagobeth.

Not checked: how the deck plays by hand, and macOS. Nothing is missing for Shagobeth: his portrait is already in his folder.

## What's next

Play with the deck and tune it; a Purple look for the board if the owner wants one.
