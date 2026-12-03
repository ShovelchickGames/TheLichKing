// 261203_code
// 261203_documentation

namespace TheLichKing.Rules;

/// <summary>What the current turn is doing.</summary>
internal enum TurnPhase
{
    /// <summary>Cards are being cast.</summary>
    Play,
    /// <summary>Cards are attacking.</summary>
    Battle,
    /// <summary>The turn is over except for discarding down to the hand size.</summary>
    End,
    /// <summary>The game has ended.</summary>
    Over
}

/// <summary>One side's cards and life.</summary>
internal sealed class PlayerState
{
    private readonly List<CardDefinition> _deck;
    private readonly List<CardDefinition> _hand = [];
    private readonly List<CardDefinition> _discard = [];

    /// <summary>Sets up a side with an unshuffled deck, an empty hand and an empty board.</summary>
    /// <param name="rules">The rules giving the starting life and the number of slots.</param>
    /// <param name="deck">The cards in the deck.</param>
    internal PlayerState(GameRules rules, IEnumerable<CardDefinition> deck)
    {
        _deck = [.. deck];
        Life = rules.StartingLife;
        Slots = new CardDefinition?[rules.BoardSlots];
        CastThisTurn = new bool[rules.BoardSlots];
        Damage = new int[rules.BoardSlots];
        Bonus = new int[rules.BoardSlots];
        Occupants = new int[rules.BoardSlots];
    }

    /// <summary>Life points left. A side with none has lost.</summary>
    public int Life { get; internal set; }

    /// <summary>The number in this side's Mana Well. Zero until its first turn.</summary>
    public int ManaWell { get; internal set; }

    /// <summary>Mana left to cast with this turn.</summary>
    public int Mana { get; internal set; }

    /// <summary>The cards held, oldest first.</summary>
    public IReadOnlyList<CardDefinition> Hand => _hand;

    /// <summary>The destroyed cards, in the order they were destroyed.</summary>
    public IReadOnlyList<CardDefinition> Discard => _discard;

    /// <summary>The cards left to draw. The last one is the top of the deck.</summary>
    public IReadOnlyList<CardDefinition> Deck => _deck;

    /// <summary>The board, one entry per slot. An empty slot is <see langword="null"/>.</summary>
    internal CardDefinition?[] Slots { get; }

    /// <summary>Marks the slots filled during the current turn.</summary>
    internal bool[] CastThisTurn { get; }

    /// <summary>The damage on the card in each slot.</summary>
    internal int[] Damage { get; }

    /// <summary>
    /// Which creature is in each slot, as a number given when it was cast, unique in the game; zero for an empty slot.
    /// Copies of one card are the same object, so this is what tells one creature from another copy cast later.
    /// </summary>
    internal int[] Occupants { get; }

    /// <summary>The defense a spell has added to the card in each slot, until this side's next turn.</summary>
    internal int[] Bonus { get; }

    /// <summary>The damage it would now take to destroy the card in a slot.</summary>
    /// <param name="slot">The slot, counted from zero.</param>
    /// <returns>The card's defense, less its damage, plus any bonus; zero if the slot is empty.</returns>
    public int DefenseAt(int slot) => Slots[slot] is { } card ? card.Defense - Damage[slot] + Bonus[slot] : 0;

    /// <summary>Looks at one slot on the board.</summary>
    /// <param name="slot">The slot, counted from zero.</param>
    /// <returns>The card in the slot, or <see langword="null"/> if it is empty.</returns>
    public CardDefinition? CardAt(int slot) => Slots[slot];

    /// <summary>Puts the deck in a random order.</summary>
    /// <param name="random">The source of randomness.</param>
    internal void Shuffle(Random random)
    {
        for (int i = _deck.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
        }
    }

    /// <summary>Moves the top card of the deck to the hand.</summary>
    /// <returns><see langword="false"/> if the deck is empty; otherwise, <see langword="true"/>.</returns>
    internal bool Draw()
    {
        if (_deck.Count == 0)
            return false;

        _hand.Add(_deck[^1]);
        _deck.RemoveAt(_deck.Count - 1);
        return true;
    }

    /// <summary>Puts the hand in order; cards that compare equal keep their places.</summary>
    /// <param name="order">How two cards compare.</param>
    internal void SortHand(Comparison<CardDefinition> order)
    {
        // OrderBy is stable, unlike List.Sort.
        CardDefinition[] sorted = [.. _hand.OrderBy(card => card, Comparer<CardDefinition>.Create(order))];
        _hand.Clear();
        _hand.AddRange(sorted);
    }

    /// <summary>Removes a card from the hand.</summary>
    /// <param name="index">The card's position in the hand.</param>
    /// <returns>The card removed.</returns>
    internal CardDefinition TakeFromHand(int index)
    {
        CardDefinition card = _hand[index];
        _hand.RemoveAt(index);
        return card;
    }

    /// <summary>Puts a card that never reached the board, such as a spell, on the discard pile.</summary>
    /// <param name="card">The card.</param>
    internal void AddToDiscard(CardDefinition card) => _discard.Add(card);

    /// <summary>Moves the card in a slot to the discard pile.</summary>
    /// <param name="slot">A slot that holds a card.</param>
    internal void DiscardFromSlot(int slot)
    {
        _discard.Add(Slots[slot]!);
        Slots[slot] = null;
        Damage[slot] = 0;
        Bonus[slot] = 0;
        Occupants[slot] = 0;
    }
}

/// <summary>One card's attack, as resolved.</summary>
/// <param name="Attacker">The side that attacked.</param>
/// <param name="Slot">The slot the attack came from, counted from zero.</param>
/// <param name="Card">The attacking card.</param>
/// <param name="Blocker">The card opposite, or <see langword="null"/> if the attack hit the other side.</param>
/// <param name="BlockerDestroyed">True if the attack sent the blocker to the discard pile.</param>
internal sealed record AttackResult(
    Side Attacker, int Slot, CardDefinition Card, CardDefinition? Blocker, bool BlockerDestroyed,
    int ExcessDamage = 0);

/// <summary>A spell, as resolved.</summary>
/// <param name="Caster">The side that cast it.</param>
/// <param name="TargetSide">The side of the creature it was cast on.</param>
/// <param name="Slot">That creature's slot, counted from zero.</param>
/// <param name="Spell">The spell.</param>
/// <param name="Target">The creature, or <see langword="null"/> for a spell that has no target.</param>
/// <param name="Destroyed">True if it sent the creature to the discard pile.</param>
/// <param name="Fizzled">True if its creature was gone when it resolved, so it did nothing.</param>
internal sealed record SpellResult(
    Side Caster, Side TargetSide, int Slot, CardDefinition Spell, CardDefinition? Target, bool Destroyed,
    bool Fizzled = false);

/// <summary>An interrupt waiting on the stack.</summary>
/// <param name="Caster">The side that cast it.</param>
/// <param name="Card">The interrupt.</param>
/// <param name="TargetSide">The side its creature belongs to.</param>
/// <param name="Slot">The creature's slot; unused for an interrupt with no target.</param>
/// <param name="Target">The creature it was cast on, or <see langword="null"/> if it has no target.</param>
/// <param name="TargetOccupant">Which creature that was, as in <see cref="PlayerState.Occupants"/>; zero if it has no target.</param>
internal sealed record StackItem(
    Side Caster, CardDefinition Card, Side TargetSide, int Slot, CardDefinition? Target, int TargetOccupant = 0);

/// <summary>
/// A game between the two sides. Each turn the well rises and a card is drawn, the current side
/// casts creatures and spells, then its creatures attack one at a time from the first slot to the last.
/// The numbers and choices come from <see cref="GameRules"/>.
/// </summary>
internal sealed class Match
{
    private readonly PlayerState _player;
    private readonly PlayerState _opponent;
    private readonly List<StackItem> _stack = [];
    private int _nextAttackSlot;
    private int _turnsStarted;
    private int _lastOccupant;

    /// <summary>Shuffles both decks, deals the opening hands and starts the first turn.</summary>
    /// <param name="rules">The rules of the game.</param>
    /// <param name="playerDeck">The player's cards.</param>
    /// <param name="opponentDeck">The opponent's cards.</param>
    /// <param name="random">The source of randomness for shuffling.</param>
    public Match(GameRules rules, IEnumerable<CardDefinition> playerDeck,
        IEnumerable<CardDefinition> opponentDeck, Random random)
    {
        Rules = rules;
        _player = new PlayerState(rules, playerDeck);
        _opponent = new PlayerState(rules, opponentDeck);

        foreach (PlayerState side in new[] { _player, _opponent })
        {
            side.Shuffle(random);
            for (int i = 0; i < rules.OpeningHandSize; i++)
                side.Draw();
        }

        Current = rules.FirstSide switch
        {
            FirstSide.Player => Side.Player,
            FirstSide.Opponent => Side.Opponent,
            _ => random.Next(2) == 0 ? Side.Player : Side.Opponent,
        };
        StartTurn();
    }

    /// <summary>The rules of this game.</summary>
    public GameRules Rules { get; }

    /// <summary>The side whose turn it is.</summary>
    public Side Current { get; private set; }

    /// <summary>What the current turn is doing.</summary>
    public TurnPhase Phase { get; private set; }

    /// <summary>The side that won, or <see langword="null"/> while the game is running.</summary>
    public Side? Winner { get; private set; }

    /// <summary>True when the game ended because the loser could not draw.</summary>
    public bool LostByEmptyDeck { get; private set; }

    /// <summary>The cards and life of one side.</summary>
    /// <param name="side">The side to look at.</param>
    /// <returns>That side's state.</returns>
    public PlayerState this[Side side] => side == Side.Player ? _player : _opponent;

    /// <summary>Finds the opposing side.</summary>
    /// <param name="side">One side.</param>
    /// <returns>The other side.</returns>
    public static Side Other(Side side) => side == Side.Player ? Side.Opponent : Side.Player;

    /// <summary>The spell cast by the latest <see cref="Cast"/>, or <see langword="null"/> if it was a creature.</summary>
    public SpellResult? LastSpell { get; private set; }

    /// <summary>Finds whose slots a card in the current side's hand is played on.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns>The opponent for a damaging spell; otherwise the current side.</returns>
    public Side TargetSide(int handIndex) => TargetSideOf(Current, this[Current].Hand[handIndex]);

    /// <summary>Finds whose slots a card is played on, when a side casts it.</summary>
    /// <param name="caster">The side casting the card.</param>
    /// <param name="card">The card.</param>
    /// <returns>The opponent for a damaging spell; otherwise the caster.</returns>
    public Side TargetSideOf(Side caster, CardDefinition card) =>
        card.IsSpell && card.NeedsTarget
        && (card.Damage > 0 ? Rules.DamageSpellsTarget : Rules.BonusSpellsTarget) == SpellTarget.Enemy
            ? Other(caster)
            : caster;

    /// <summary>The interrupts waiting to resolve, oldest first. The last one resolves first.</summary>
    public IReadOnlyList<StackItem> Stack => _stack;

    /// <summary>Checks whether the current side may cast a card from its hand now.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns><see langword="true"/> if the card can be cast now; otherwise, <see langword="false"/>.</returns>
    public bool CanCast(int handIndex)
    {
        PlayerState side = this[Current];
        if (Phase != TurnPhase.Play || handIndex < 0 || handIndex >= side.Hand.Count
            || side.Hand[handIndex].Cost > side.Mana || side.Hand[handIndex].Type == CardType.Interrupt)
        {
            return false;
        }

        // A creature needs room; a spell that is cast on a creature needs something to hit.
        CardDefinition card = side.Hand[handIndex];
        return card.Type == CardType.Creature ? Array.IndexOf(side.Slots, null) >= 0
            : !card.NeedsTarget || Array.Exists(this[TargetSide(handIndex)].Slots, c => c is not null);
    }

    /// <summary>Checks whether a side may cast an interrupt from its hand now, on either side's turn.</summary>
    /// <param name="side">The side casting.</param>
    /// <param name="handIndex">The card's position in that side's hand.</param>
    /// <returns><see langword="true"/> if the card is an interrupt, affordable, with a target if it needs one.</returns>
    public bool CanCastInterrupt(Side side, int handIndex)
    {
        PlayerState caster = this[side];
        if (Phase == TurnPhase.Over || handIndex < 0 || handIndex >= caster.Hand.Count
            || caster.Hand[handIndex].Type != CardType.Interrupt
            || caster.Hand[handIndex].Cost > (Rules.CastingSpendsMana ? caster.Mana : caster.ManaWell))
        {
            return false;
        }

        CardDefinition card = caster.Hand[handIndex];
        return !card.NeedsTarget
            || Array.Exists(this[TargetSideOf(side, card)].Slots, c => c is not null);
    }

    /// <summary>Checks whether a side may cast an interrupt at a particular slot.</summary>
    /// <param name="side">The side casting.</param>
    /// <param name="handIndex">The card's position in that side's hand.</param>
    /// <param name="slot">The slot of the creature it is cast on; ignored for an interrupt with no target.</param>
    /// <returns><see langword="true"/> if <see cref="CastInterrupt"/> would succeed.</returns>
    public bool CanCastInterruptAt(Side side, int handIndex, int slot)
    {
        if (!CanCastInterrupt(side, handIndex))
            return false;

        CardDefinition card = this[side].Hand[handIndex];
        return !card.NeedsTarget
            || (slot >= 0 && slot < Rules.BoardSlots && this[TargetSideOf(side, card)].Slots[slot] is not null);
    }

    /// <summary>Casts an interrupt. It joins the stack and does nothing until <see cref="ResolveStack"/>.</summary>
    /// <param name="side">The side casting.</param>
    /// <param name="handIndex">The card's position in that side's hand.</param>
    /// <param name="slot">The slot of the creature it is cast on; ignored for an interrupt with no target.</param>
    /// <returns><see langword="false"/>, changing nothing, if the rules do not allow it.</returns>
    public bool CastInterrupt(Side side, int handIndex, int slot)
    {
        if (!CanCastInterruptAt(side, handIndex, slot))
            return false;

        PlayerState caster = this[side];
        CardDefinition card = caster.Hand[handIndex];
        Side targetSide = TargetSideOf(side, card);
        CardDefinition? target = card.NeedsTarget ? this[targetSide].Slots[slot] : null;
        caster.TakeFromHand(handIndex);
        if (Rules.CastingSpendsMana)
            caster.Mana -= card.Cost;
        _stack.Add(new StackItem(side, card, targetSide, card.NeedsTarget ? slot : 0, target,
            card.NeedsTarget ? this[targetSide].Occupants[slot] : 0));
        return true;
    }

    /// <summary>Resolves the newest interrupt on the stack: last in, first out.</summary>
    /// <returns>What it did, or <see langword="null"/> if the stack is empty.</returns>
    public SpellResult? ResolveStack()
    {
        if (_stack.Count == 0)
            return null;

        StackItem item = _stack[^1];
        _stack.RemoveAt(_stack.Count - 1);
        PlayerState caster = this[item.Caster];
        // A game that has ended, or a creature that is gone, leaves the interrupt with nothing to do.
        bool gone = Phase == TurnPhase.Over
            || (item.Target is not null && this[item.TargetSide].Occupants[item.Slot] != item.TargetOccupant);
        SpellResult result = gone
            ? new SpellResult(item.Caster, item.TargetSide, item.Slot, item.Card, item.Target, false, Fizzled: true)
            : Apply(item.Caster, item.Card, item.TargetSide, item.Slot);
        caster.AddToDiscard(item.Card);
        LastSpell = result;
        return result;
    }

    /// <summary>Does what a ritual or interrupt says.</summary>
    /// <param name="caster">The side that cast it.</param>
    /// <param name="card">The spell.</param>
    /// <param name="targetSide">The side its creature belongs to.</param>
    /// <param name="slot">The creature's slot.</param>
    /// <returns>What it did.</returns>
    private SpellResult Apply(Side caster, CardDefinition card, Side targetSide, int slot)
    {
        PlayerState owner = this[targetSide];
        PlayerState self = this[caster];
        CardDefinition? target = card.NeedsTarget ? owner.Slots[slot] : null;
        bool destroyed = false;
        if (card.Damage > 0)
            destroyed = Hit(owner, slot, card.Damage);
        else if (card.DefenseBonus > 0)
            owner.Bonus[slot] += card.DefenseBonus;
        self.Life += card.Heal;
        self.ManaWell += card.Mana;
        self.Mana += card.Mana;
        for (int i = 0; i < card.Draw; i++)
        {
            if (!self.Draw() && Rules.EmptyDeckLoses)
            {
                LostByEmptyDeck = true;
                End(winner: Other(caster));
                break;
            }
        }

        return new SpellResult(caster, targetSide, slot, card, target, destroyed);
    }

    /// <summary>Checks whether the current side may cast a card from its hand at a particular slot.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <param name="slot">The slot, as for <see cref="Cast"/>.</param>
    /// <returns><see langword="true"/> if <see cref="Cast"/> would succeed.</returns>
    public bool CanCastAt(int handIndex, int slot)
    {
        if (!CanCast(handIndex))
            return false;

        CardDefinition card = this[Current].Hand[handIndex];
        if (card.IsSpell && !card.NeedsTarget)
            return true;

        return slot >= 0 && slot < Rules.BoardSlots && (card.IsSpell
            ? this[TargetSide(handIndex)].Slots[slot] is not null
            : this[Current].Slots[slot] is null);
    }

    /// <summary>Checks whether a creature is waiting out the turn it was cast.</summary>
    /// <param name="side">The side the slot belongs to.</param>
    /// <param name="slot">The slot, counted from zero.</param>
    /// <returns>True until that turn ends, if new cards cannot attack.</returns>
    public bool IsAsleep(Side side, int slot) =>
        side == Current && Phase != TurnPhase.Over && !Rules.NewCardsCanAttack
        && this[side].Slots[slot] is not null && this[side].CastThisTurn[slot];

    /// <summary>Casts a card from the current side's hand.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <param name="slot">
    /// Counted from zero: for a creature, the empty slot to fill; for a spell, the slot of the creature it is
    /// cast on, which belongs to <see cref="TargetSide"/>.
    /// </param>
    /// <returns><see langword="false"/>, changing nothing, if the rules do not allow it.</returns>
    public bool Cast(int handIndex, int slot)
    {
        if (!CanCastAt(handIndex, slot))
            return false;

        PlayerState side = this[Current];
        Side targetSide = TargetSide(handIndex);
        CardDefinition card = side.Hand[handIndex];
        bool spell = card.IsSpell;
        side.TakeFromHand(handIndex);
        if (Rules.CastingSpendsMana)
            side.Mana -= card.Cost;

        if (spell)
        {
            LastSpell = Apply(Current, card, targetSide, slot);
            side.AddToDiscard(card);
        }
        else
        {
            side.Slots[slot] = card;
            side.Occupants[slot] = ++_lastOccupant;
            side.CastThisTurn[slot] = true;
            LastSpell = null;
        }

        return true;
    }

    /// <summary>Damages the creature in a slot.</summary>
    /// <param name="owner">The side the creature belongs to.</param>
    /// <param name="slot">A slot that holds a creature.</param>
    /// <param name="damage">The damage done.</param>
    /// <returns>True if the creature was destroyed.</returns>
    private bool Hit(PlayerState owner, int slot, int damage)
    {
        if (damage >= owner.DefenseAt(slot))
        {
            owner.DiscardFromSlot(slot);
            return true;
        }

        if (Rules.DamageCarriesOver)
            owner.Damage[slot] += damage;
        return false;
    }
    /// <summary>Ends the current side's casting. Does nothing outside the play phase.</summary>
    public void BeginBattle()
    {
        if (Phase != TurnPhase.Play)
            return;

        Phase = TurnPhase.Battle;
        _nextAttackSlot = 0;
    }

    /// <summary>Resolves the next attack, or passes the turn when no card is left to attack.</summary>
    /// <returns>
    /// The attack resolved, or <see langword="null"/> if the turn passed or there is no battle.
    /// </returns>
    public AttackResult? StepBattle()
    {
        if (Phase != TurnPhase.Battle)
            return null;

        PlayerState attacker = this[Current];
        PlayerState defender = this[Other(Current)];
        while (_nextAttackSlot < Rules.BoardSlots)
        {
            int slot = _nextAttackSlot++;
            if (attacker.Slots[slot] is not { } card
                || (attacker.CastThisTurn[slot] && !Rules.NewCardsCanAttack))
            {
                continue;
            }

            CardDefinition? blocker = defender.Slots[slot];
            bool destroyed = false;
            int excess = 0;
            if (blocker is null)
            {
                defender.Life -= card.Attack;
                if (defender.Life <= 0)
                    End(winner: Current);
            }
            else
            {
                // The blocker takes the damage; the rules say whether what it cannot take goes on to its side.
                int beyond = card.Attack - defender.DefenseAt(slot);
                destroyed = Hit(defender, slot, card.Attack);
                if (destroyed && Rules.ExcessDamageHitsPlayer && beyond > 0)
                {
                    excess = beyond;
                    defender.Life -= excess;
                    if (defender.Life <= 0)
                        End(winner: Current);
                }
            }

            return new AttackResult(Current, slot, card, blocker, destroyed, excess);
        }

        // Otherwise the spent mana shows until this side's next turn fills the well.
        if (Rules.ManaRefills == ManaRefill.TurnEnd)
            attacker.Mana = attacker.ManaWell;
        // The End phase: a side with too many cards discards before the turn passes.
        if (attacker.Hand.Count > HandLimit(Current))
        {
            Phase = TurnPhase.End;
            return null;
        }

        PassTurn();
        return null;
    }

    /// <summary>The most cards a side keeps in hand at the end of its turn.</summary>
    /// <param name="side">The side.</param>
    /// <returns>The limit; the rules' hand size unless something overrides it.</returns>
    public int HandLimit(Side side) => Rules.MaxHandSize;

    /// <summary>How many cards the current side still has to discard, in the End phase.</summary>
    public int MustDiscard => Phase == TurnPhase.End ? Math.Max(0, this[Current].Hand.Count - HandLimit(Current)) : 0;

    /// <summary>Discards a card from the current side's hand in the End phase, passing the turn once the hand is small enough.</summary>
    /// <param name="handIndex">The card's position in the hand.</param>
    /// <returns>True if the card was discarded.</returns>
    public bool Discard(int handIndex)
    {
        PlayerState side = this[Current];
        if (Phase != TurnPhase.End || handIndex < 0 || handIndex >= side.Hand.Count)
            return false;

        side.AddToDiscard(side.TakeFromHand(handIndex));
        if (side.Hand.Count <= HandLimit(Current))
            PassTurn();
        return true;
    }

    /// <summary>Gives the turn to the other side.</summary>
    private void PassTurn()
    {
        Current = Other(Current);
        StartTurn();
    }

    /// <summary>Raises the current side's Mana Well and draws, ending the game if it cannot draw.</summary>
    private void StartTurn()
    {
        PlayerState side = this[Current];
        side.ManaWell = side.ManaWell == 0 ? Rules.ManaWellStart : side.ManaWell + Rules.ManaWellIncrease;
        side.Mana = side.ManaWell;
        Array.Clear(side.CastThisTurn);
        if (Rules.DefenseBonusLasts == BonusDuration.UntilNextTurn)
            EndBonuses(side);
        Phase = TurnPhase.Play;

        if (_turnsStarted++ == 0 && !Rules.FirstSideDrawsOnFirstTurn)
            return;

        for (int i = 0; i < Rules.CardsDrawnPerTurn; i++)
        {
            if (!side.Draw() && Rules.EmptyDeckLoses)
            {
                LostByEmptyDeck = true;
                End(winner: Other(Current));
                return;
            }
        }
    }

    // Ends the bonuses of a side's creatures, where the rules say they only last until its next turn.
    /// <summary>
    /// Removes a side's defense bonuses, discarding any creature that then has less than 1 defense left.
    /// </summary>
    /// <param name="side">The side whose turn is starting.</param>
    private void EndBonuses(PlayerState side)
    {
        for (int slot = 0; slot < Rules.BoardSlots; slot++)
        {
            if (side.Bonus[slot] == 0)
                continue;

            side.Bonus[slot] = 0;
            if (side.DefenseAt(slot) < 1)
                side.DiscardFromSlot(slot);
        }
    }

    /// <summary>Finishes the game.</summary>
    /// <param name="winner">The side that won.</param>
    private void End(Side winner)
    {
        Winner = winner;
        Phase = TurnPhase.Over;
    }
}
