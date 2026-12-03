# The Making of The Lich King

A running, human-readable story of how the game gets built: what we decided, what we tried, what broke, and why things look the way they do. It is not a changelog (see [CHANGELOG](../CHANGELOG.md) for releases) and not a raw commit log. Think of it as a developer diary you could hand to a curious player.

*The Lich King* starts from *The Dragon*. The story up to that point is in *The Dragon's* own making-of (its chapters 001 to 041); where this repository's files mention "chapter 037" or the like, they mean *The Dragon's* chapters.

## How to write a chapter

- One numbered, dated chapter for each meaningful step. Numbers are never reused or renumbered.
- Start from [`_TEMPLATE.md`](_TEMPLATE.md), and be honest about what was verified and what was not.
- Put images or attachments in `assets/<chapter>/`, such as `assets/001-setup/`.
- Add the chapter to the table below.
- Changes made with another AI tool are the owner's; record them in a chapter credited to that tool.

## Chapters

| # | Date | Chapter | Summary |
| --- | --- | --- | --- |
| 001 | 2026-12-03 | [Setting up from The Dragon](001-setup.md) | The Dragon's engine and content come across under the new name. |
| 002 | 2026-12-03 | [Alpha, and a full screen with black bars](002-alpha-and-fullscreen.md) | The first set is renamed Alpha (ALPH); the board keeps its ratio, centered with black bars, in any window size and in F11 full screen. |
| 003 | 2026-12-03 | [The official card types](003-card-types.md) | Creature, Interrupt, Ritual, Charm and Relic; the old instants and sorceries are renamed. |
| 004 | 2026-12-03 | [The official rarities](004-card-rarities.md) | Common, Uncommon, Rare and Epic, defined in data; cards may name one. |
| 005 | 2026-12-03 | [The Beta set](005-beta-set.md) | Beta reprints Alpha under the same names, adds one card, and gives every card a rarity. |
| 006 | 2026-12-03 | [Shagobeth is the player](006-shagobeth-plays.md) | Shagobeth replaces Abbazagorath as the player, with a deck of forty purple Beta cards. |
| 007 | 2026-12-03 | [Rarity colors on the set icon](007-rarity-colors.md) | The set icon is drawn in its card's rarity color, outline, gradient and glow, all from data. |
| 008 | 2026-12-03 | [Larger rules text on large cards](008-larger-rules-text.md) | Rules text is 30% larger on hovered and enlarged cards, from data, and shrinks to fit. |
| 009 | 2026-12-03 | [No black bars when the board opens](009-no-bars-at-start.md) | The board opens in a 1280×720 window, its own shape, so it starts with no bars. |
| 010 | 2026-12-03 | [The window keeps its shape](010-window-keeps-its-shape.md) | Resizing and maximizing keep the 16:9 shape with no bars; bars only in full screen. |
| 011 | 2026-12-03 | [The opponent's life counter and the player's mana counter stop touching](011-portrait-gap.md) | The opponent's portrait moves back up, to where the old window put it, from a new top margin in data. |
| 012 | 2026-12-03 | [A smooth sort arrow, a closer sort button, and questions before leaving](012-sort-control-and-questions.md) | The sort arrow is smooth and follows the name; Esc asks to forfeit on the board and to exit on the title screen. |
| 013 | 2026-12-03 | [Fixes from a code review](013-review-fixes.md) | Sort order, interrupt cost, settings checks, a version stamp for AppData, frame data and a resize guard are fixed. |
| 014 | 2026-12-03 | [Splitting up the board scene](014-splitting-the-board-scene.md) | Card drawing, card text, geometry, life changes and sleep icons move out of the 2,400-line board scene; the pure parts get tests. |
| 015 | 2026-12-03 | [Layout computed once per match](015-layout-computed-once.md) | The board keeps its design-pixel positions and the hand's spread instead of working them out many times a frame. |
| 016 | 2026-12-03 | [Telling one copy of a card from another](016-creature-identity.md) | Creatures on the board get their own numbers, so an interrupt cannot hit a later copy of its target. |
| 017 | 2026-12-03 | [Fewer file reads](017-fewer-file-reads.md) | The set and mob files are read once per match start, and spell effects once per match. |
| 018 | 2026-12-03 | [Bounding the font's memory](018-bounded-font-memory.md) | Letter images are sized to the text, and the sizes kept are capped, so dragging a window edge cannot pile up memory. |
| 019 | 2026-12-03 | [Tidying leftovers](019-tidying-leftovers.md) | AGENT.md links are fixed; unused root images and the empty content pipeline are removed. |
| 020 | 2026-12-03 | [Small code and test fixes](020-small-code-fixes.md) | Stray comments, an unused `HandLimit` parameter and the oversized match test file are tidied. |
| 021 | 2026-12-03 | [Pinned packages and the SDK note](021-pinned-packages.md) | MonoGame is pinned, NuGet lock files are on, and the preview SDK need is written down. |
| 022 | 2026-12-03 | [Game-specific things move into AppData](022-game-specific-things-into-data.md) | The quit questions, cost circle, bar colours, small text conventions, card folders and the game's name leave the C#. |
| 023 | 2026-12-03 | [Removing unused code](023-removing-unused-code.md) | Unused text-on-a-curve code, dead members, unreachable guards, the splash fallback and three unused fonts go. |
| 024 | 2026-12-03 | [Closing The Lich King](024-closing-the-lich-king.md) | The iteration is gathered in one place, the documents are brought up to the game, and version 1.0.0.0 is checked: build, tests, a Release publish and a fresh run. |
| 025 | 2026-12-03 | [What carries forward](025-what-carries-forward.md) | What the next game takes from *The Lich King*, and what it leaves behind. |
