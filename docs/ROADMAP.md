# The Lich King: Roadmap

*The Lich King* is finished at version 1.0.0.0 (2026-12-03). Its story, player character, opponents, colours and new mechanics are for the owner to set; none is decided here. The lists below are engineering and content work left in this game, taken as ideas for any later iteration, not promises.

## Owner's plans, not yet set

- The Lich King's story and the lore that goes with it (see [Carried over](lore/Carried-Over.md)).
- The player character's title and story. The brief names Shagobeth "the Forsaken"; the data does not yet say so.
- The opponents. Zombies, Rats and Bats are carried over from *The Dragon*.
- Mechanics beyond the card types now in the game.

## Game

- Give Start, Draw, Mana, Secondary and Cleanup steps of their own, so the phase strip is more than a display.
- Give the computer opponent interrupts to cast.
- Set the rules for Charm and Relic, the two permanent card types.
- Give the destroyed count a mechanic, or remove it.
- Give Epic a card, and give the other sets rarities.
- Replace the placeholder set icons.
- Art for The Rogue's and The Dragon's sets, and for the mobs' cards.
- Decide whether a card's cost circle should show red whenever it cannot be dragged, or only when its cost is more than the Mana available.

## Engineering

- Check the game on screen and on Windows, and publish and play a copy from a fresh folder on each platform.
- Measure the memory of a drag-resize, and cap the font's sizes further if it climbs.
- Add continuous integration, with `ContinuousIntegrationBuild` and the committed lock files.
- Move the turn's shape and attack order into `Rules.json` once the mechanics are settled (see [What carries forward](making-of/025-what-carries-forward.md)).

See also [Known issues](KNOWN-ISSUES.md) and [What carries forward](making-of/025-what-carries-forward.md).
