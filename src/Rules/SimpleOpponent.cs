// 261203_code
// 261203_documentation

namespace TheLichKing.Rules;

/// <summary>What an opponent weighs when choosing which card to cast.</summary>
internal enum CardPreference
{
    /// <summary>The most expensive card first.</summary>
    HighestCost,
    /// <summary>The cheapest card first.</summary>
    LowestCost,
    /// <summary>The hardest hitting card first.</summary>
    HighestAttack,
    /// <summary>The weakest hitting card first.</summary>
    LowestAttack,
    /// <summary>The toughest card first.</summary>
    HighestDefense,
    /// <summary>The frailest card first.</summary>
    LowestDefense
}

/// <summary>A kind of empty slot, judged by what is opposite it.</summary>
internal enum SlotChoice
{
    /// <summary>The card opposite would be destroyed by one attack of the card being cast.</summary>
    Destroy,
    /// <summary>Nothing is opposite.</summary>
    Open,
    /// <summary>The card opposite would survive.</summary>
    Other
}

/// <summary>What a damaging spell would do to a creature.</summary>
internal enum DamageTarget
{
    /// <summary>Destroy it.</summary>
    Destroy,
    /// <summary>Leave it on the board.</summary>
    Survive
}

/// <summary>Which end of a row to take from.</summary>
internal enum BoardEnd
{
    /// <summary>The first creature from the left.</summary>
    Leftmost,
    /// <summary>The first creature from the right.</summary>
    Rightmost
}

/// <summary>How a computer opponent plays, from its data file in an Actor or Mob folder.</summary>
/// <param name="CastPriority">How cards are compared; each entry breaks ties left by the ones before.</param>
/// <param name="SlotPreference">The kinds of slot, best first. All three must be listed once.</param>
internal sealed record OpponentBehavior(
    CardPreference[] CastPriority, SlotChoice[] SlotPreference,
    DamageTarget[] DamageTargetPreference, BoardEnd BonusTarget)
{
    /// <summary>Checks that every kind of slot is ranked exactly once.</summary>
    /// <param name="file">The data file's name, used in the error message.</param>
    /// <returns>This behaviour.</returns>
    /// <exception cref="InvalidDataException">
    /// A kind of slot is missing or listed twice.
    /// </exception>
    public OpponentBehavior Validate(string file)
    {
        if (!SlotPreference.Order().SequenceEqual(Enum.GetValues<SlotChoice>()))
            throw new InvalidDataException($"{file} must list Destroy, Open and Other once each.");

        return DamageTargetPreference.Order().SequenceEqual(Enum.GetValues<DamageTarget>())
            ? this
            : throw new InvalidDataException($"{file}: \"damageTargetPreference\" must list Destroy and Survive once each.");
    }
}

/// <summary>A plain computer opponent: casts cards one at a time in the order its behaviour prefers.</summary>
internal static class SimpleOpponent
{
    /// <summary>
    /// Chooses the card the current side discards in the End phase: an interrupt, which the opponent cannot cast,
    /// or otherwise the one it would least like to cast.
    /// </summary>
    /// <param name="match">The game being played.</param>
    /// <param name="behavior">How this opponent plays.</param>
    /// <returns>The hand position.</returns>
    public static int ChooseDiscard(Match match, OpponentBehavior behavior)
    {
        PlayerState self = match[match.Current];
        // The opponent never casts interrupts, so they are the cards it wants least.
        int dead = self.Hand.ToList().FindIndex(card => card.Type == CardType.Interrupt);
        if (dead >= 0)
            return dead;

        int worst = 0;
        for (int i = 1; i < self.Hand.Count; i++)
        {
            if (Prefers(self.Hand[worst], self.Hand[i], behavior) > 0)
                worst = i;
        }

        return worst;
    }

    /// <summary>Chooses the next cast for the current side.</summary>
    /// <param name="match">The game being played.</param>
    /// <param name="behavior">How this opponent plays.</param>
    /// <returns>The hand position and slot, or <see langword="null"/> when there is nothing to cast.</returns>
    public static (int HandIndex, int Slot)? ChooseCast(Match match, OpponentBehavior behavior)
    {
        PlayerState self = match[match.Current];
        PlayerState foe = match[Match.Other(match.Current)];

        int best = -1;
        for (int i = 0; i < self.Hand.Count; i++)
        {
            if (match.CanCast(i) && (best < 0 || Compare(self.Hand[i], self.Hand[best]) > 0))
                best = i;
        }

        if (best < 0)
            return null;

        CardDefinition card = self.Hand[best];
        // The behavior says which creature a spell goes at, in whichever row the rules give it.
        if (card.IsSpell)
        {
            if (!card.NeedsTarget)
                return (best, 0);

            PlayerState row = match[match.TargetSide(best)];
            IEnumerable<int> creatures = Enumerable.Range(0, match.Rules.BoardSlots)
                .Where(s => row.CardAt(s) is not null);
            if (card.Damage == 0)
                return (best, behavior.BonusTarget == BoardEnd.Leftmost ? creatures.First() : creatures.Last());

            return (best, creatures
                .OrderBy(s => Array.IndexOf(behavior.DamageTargetPreference,
                    card.Damage >= row.DefenseAt(s) ? DamageTarget.Destroy : DamageTarget.Survive))
                .First());
        }

        int slot = Enumerable.Range(0, match.Rules.BoardSlots)
            .Where(s => self.CardAt(s) is null)
            .OrderBy(s => Array.IndexOf(behavior.SlotPreference, Kind(s)))
            .First();
        return (best, slot);

        int Compare(CardDefinition first, CardDefinition second) => Prefers(first, second, behavior);

        SlotChoice Kind(int opposite) => foe.CardAt(opposite) is null ? SlotChoice.Open
            : card.Attack >= foe.DefenseAt(opposite) ? SlotChoice.Destroy
            : SlotChoice.Other;
    }

    /// <summary>Compares two cards by how an opponent likes to cast them.</summary>
    /// <param name="first">One card.</param>
    /// <param name="second">The other card.</param>
    /// <param name="behavior">How the opponent plays.</param>
    /// <returns>Positive when the first card is preferred.</returns>
    private static int Prefers(CardDefinition first, CardDefinition second, OpponentBehavior behavior)
    {
        foreach (CardPreference preference in behavior.CastPriority)
        {
            int difference = Score(first, preference).CompareTo(Score(second, preference));
            if (difference != 0)
                return difference;
        }

        return 0;
    }

    private static int Score(CardDefinition c, CardPreference preference) => preference switch
    {
        CardPreference.HighestCost => c.Cost,
        CardPreference.LowestCost => -c.Cost,
        CardPreference.HighestAttack => c.Attack,
        CardPreference.LowestAttack => -c.Attack,
        CardPreference.HighestDefense => c.Defense,
        CardPreference.LowestDefense => -c.Defense,
        _ => throw new ArgumentOutOfRangeException(nameof(preference)),
    };
}
