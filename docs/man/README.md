# The Lich King: Manual

*The Lich King* is a one-player card battle. You play Shagobeth against a ladder of opponents: Zombies, then Rats, then Bats. Each side has a deck of 40 cards, 20 life and five slots on the board. Reduce your opponent's life to zero, or make them run out of cards to draw, to win.

This manual describes version 1.0.0.0 (2026-12-03). The rules and the cards are set by the files in `AppData/` (see its [README](../../src/AppData/README.md)), and the numbers below are what ships.

## Starting the game

1. The game opens with the Shovelchick Games intro, then the Dungine splash, then the title screen. Click, Space, Enter or the Start button skips either intro.
2. On the title screen the **Play** button appears after three seconds. Click once to bring it up at once; click it to play.
3. The intros and the title show in a fixed 1000×700 window. When play begins the window can be resized. It keeps the board's 16:9 shape, cannot be smaller than 1280×720, and cannot be bigger than your desktop.
4. Esc on the title screen asks "Exit the game?", and so does the window's Close button. Esc or Close in the intros ends the game at once.

The first time a published copy runs it unpacks `AppData.pak` to an `AppData` folder beside itself. To get the original files back, or to take an updated game's data, delete that folder.

## The board

The top half is **The Opponent** and the bottom half is **The Player**. Along the line between them are the turn phases and the round **End Turn** button.

- **Portrait and name.** At the left of each side. A ring round the portrait shows the character's colours, and glows while it is that side's turn.
- **Life** is the curved band at the bottom of the portrait. When life changes, the change ("-3" or "+3") appears to its right, fades in, stays for about two seconds and fades out, while the band flashes red for each point lost or green for each point gained.
- **Mana** is the curved band at the top of the portrait: the Mana left this turn, and the size of your Mana Well (for example 3/4).
- **Deck, discard and destroyed counts** are the three small bands at the left of the ring. The destroyed count is always 0 for now.
- **Slots.** Five dashed boxes on each side. A creature you cast fills one.
- **Your hand** is the fan of cards along the bottom.
- **The stack** of interrupts, when there are any, shows in the middle of the board.

## A turn

The strip shows eight phases: Start, Draw, Mana, Primary, Combat, Secondary, Cleanup and End. The current one is in a box that slides to the next. Primary, Combat and End are steps you play through. The other five are shown, but their work happens when a turn begins, so they are never boxed.

1. **Start of turn.** Your Mana Well rises by one (it starts at 1), your Mana is set to the well, and you draw a card. Your opening hand is seven cards. A random side goes first, and it draws on its first turn too.
2. **Primary.** Cast cards by dragging them from your hand onto a slot. Each card costs its number in Mana, and casting spends it. A creature goes on an empty slot on your side. A damage spell is dropped on an opposing creature, a defense spell on one of your own, and a heal, draw or Mana spell anywhere on your row of slots. A card you cannot cast now has a dark red cost circle.
3. **Combat.** Click **End Turn** to start combat. Your creatures attack one at a time, from the first slot to the last. A creature cast this turn does not attack. If the opposing slot holds a creature, that creature takes the damage: damage stays on it, and it is destroyed when its damage reaches its defense. The extra damage does not reach the player. If the opposing slot is empty, the attack hits that side's life directly. Your Mana returns to the size of the well when combat ends.
4. **End.** If you hold more than seven cards, click cards in your hand to discard them, one at a time, until you have seven. The prompt "Discard N" appears above your hand. Then the turn passes.

**Interrupts** are the exception to the turn's order. You can drag one from your hand at any time, including on the opponent's turn, onto a valid target. It waits on the stack for about a second and a half, and the other side may answer it. The newest interrupt resolves first. An interrupt whose creature has gone does nothing.

The opponent plays the same way, by itself, except that it does not cast interrupts yet.

## Cards

A card has a name, a **cost** (the circle at the top right), a type line and, on a full card, the set's icon at the right of the type bar. Its frame colour shows its colour: Purple, Red, White, Blue, Green or Colorless.

- **Creatures** have attack and defense, shown as attack/defense at the bottom of the card.
- **Rituals** are cast on your own turn and act once; a spell does one thing: damage, defense, heal, draw or Mana. A defense bonus lasts until your next turn.
- **Interrupts** are the cards that can be cast at any time (see above).
- **Charm and Relic** are recognised, but no card has either type yet, so none can be played.
- **Rarity.** Beta's cards are Common, Uncommon or Rare, and their set icon is painted in that rarity's colour. Alpha's cards and the other sets' have no rarity yet.
- **Card art.** Alpha and Beta have a picture for every card, shown on a full card. Cards in your hand at rest show no art, so more of their words fit.

### Reading your hand

At rest, each card in hand shows its name, cost, type, rules text and numbers in a shorter form. **Hover** over a card to raise it to a larger size (270×378 pixels). **Right-click** a card in your hand or on the board to enlarge it in the middle of the window (350×490 pixels). Click anywhere, or press Esc, to put the enlarged card away.

### Sorting your hand

At the bottom of the screen, just left of where your hand starts, are two controls:

- **The sort name** (NAME at the start). Click it to sort by the next key: Name, Color, Cost, Type, Attack, Defense and Rarity, then back to Name. Cards that a key does not tell apart are put in order by name, and then by the other keys.
- **The arrow** to its right. Click it to flip between descending (pointing down, the start) and ascending (pointing up). The hand re-sorts at once.

Your hand is sorted by name when a match begins.

## Opponents and winning

You face Zombies, then Rats, then Bats (see `Match.json`). Win to meet the next. Lose, and the ladder starts again at Zombies. After the last win it also starts again. A side loses when its life reaches zero, or when it must draw from an empty deck.

When a battle ends, **Victory** or **Defeat** appears with the reason, and a button: **Next Battle** after a win with an opponent still to come, or **Play Again**.

## Keys and mouse

| Action | Input |
| --- | --- |
| Skip an intro | Click, Space, Enter, or the Start button on a gamepad |
| Ask to quit, or put an enlarged card away | Esc, or Back on a gamepad |
| Yes, in a question | Enter, Y, or A on a gamepad |
| No, in a question | Esc, N, or B or Back on a gamepad |
| Full screen, once play has begun | F11 |
| Cast a card | Drag it from your hand to a slot |
| Start combat | Click End Turn |
| Discard (End phase) | Click a card in your hand |
| Raise a card in hand | Hover over it |
| Enlarge a card | Right-click it; click or Esc to put it away |
| Sort your hand | Click the sort name; click the arrow to flip its direction |
| Forfeit a match | Esc during a match, then Enter or Y |

Esc asks to forfeit during a match. Answering yes returns you to the title screen, and you can play again from there.

## Known limits

See [Known issues](../KNOWN-ISSUES.md).
