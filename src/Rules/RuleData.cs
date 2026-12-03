// 261203_code
// 261203_documentation

namespace TheLichKing.Rules;

// The data the rules engine runs on. Nothing here depends on MonoGame.

/// <summary>Which player.</summary>
internal enum Side
{
    /// <summary>The person playing.</summary>
    Player,
    /// <summary>The computer.</summary>
    Opponent
}

/// <summary>What a card is.</summary>
internal enum CardType
{
    /// <summary>Stays in a slot, attacking and blocking.</summary>
    Creature,
    /// <summary>
    /// Acts once like a ritual, but may be cast at any time. It waits on the stack, where the other side may
    /// answer it, and the newest card on the stack resolves first.
    /// </summary>
    Interrupt,
    /// <summary>A ritual: acts once when cast on its caster's own turn, then goes to the discard pile.</summary>
    Ritual,
    /// <summary>A permanent that stays on the board. Its rules are not set yet, so no card may have this type.</summary>
    Charm,
    /// <summary>A permanent that stays on the board. Its rules are not set yet, so no card may have this type.</summary>
    Relic
}

/// <summary>Which side takes the first turn.</summary>
internal enum FirstSide
{
    /// <summary>The person playing.</summary>
    Player,
    /// <summary>The computer.</summary>
    Opponent,
    /// <summary>Either, chosen by chance at the start of each match.</summary>
    Random
}

/// <summary>AppData/Rules/Rules.json</summary>
/// <param name="StartingLife">Each side's life at the start.</param>
/// <param name="BoardSlots">The number of card slots on each side.</param>
/// <param name="OpeningHandSize">The cards each side draws before the first turn.</param>
/// <param name="MaxHandSize">The most cards a side keeps in hand; in the End phase it discards down to this. Cards may override it.</param>
/// <param name="DeckSize">The number of cards a deck must hold.</param>
/// <param name="MaxCopies">The most copies of one card a deck may hold.</param>
/// <param name="ManaWellStart">The Mana Well on a side's first turn.</param>
/// <param name="ManaWellIncrease">How much the well rises on each later turn.</param>
/// <param name="CardsDrawnPerTurn">The cards drawn at the start of a turn.</param>
/// <param name="CastingSpendsMana">
/// True if each cast uses up mana; false if the well only limits each card's cost.
/// </param>
/// <param name="FirstSide">The side that takes the first turn.</param>
/// <param name="FirstSideDrawsOnFirstTurn">True if the first side draws on the first turn.</param>
/// <param name="NewCardsCanAttack">True if a card can attack on the turn it is cast.</param>
/// <param name="DamageCarriesOver">
/// True if damage stays on a card until it is destroyed; false if only a single hit can destroy it.
/// </param>
internal sealed record GameRules(
    int StartingLife,
    int BoardSlots,
    int OpeningHandSize,
    int MaxHandSize,
    int DeckSize,
    int MaxCopies,
    int ManaWellStart,
    int ManaWellIncrease,
    int CardsDrawnPerTurn,
    bool CastingSpendsMana,
    FirstSide FirstSide,
    bool FirstSideDrawsOnFirstTurn,
    bool NewCardsCanAttack,
    bool DamageCarriesOver,
    SpellTarget DamageSpellsTarget,
    SpellTarget BonusSpellsTarget,
    bool ExcessDamageHitsPlayer,
    ManaRefill ManaRefills,
    BonusDuration DefenseBonusLasts,
    bool EmptyDeckLoses);

/// <summary>Whose creatures a kind of spell is cast on.</summary>
internal enum SpellTarget
{
    /// <summary>The other side's.</summary>
    Enemy,
    /// <summary>The caster's.</summary>
    Own
}

/// <summary>When mana spent in a turn shows in the well again.</summary>
internal enum ManaRefill
{
    /// <summary>As the turn ends.</summary>
    TurnEnd,
    /// <summary>As that side's next turn starts.</summary>
    TurnStart
}

/// <summary>How long a defense bonus lasts.</summary>
internal enum BonusDuration
{
    /// <summary>Until the card's side starts its next turn.</summary>
    UntilNextTurn,
    /// <summary>As long as the card stays on the board.</summary>
    Permanent
}

/// <summary>What comes after a battle.</summary>
internal enum CampaignStep
{
    /// <summary>The next opponent.</summary>
    Next,
    /// <summary>The same opponent again.</summary>
    Repeat,
    /// <summary>The first opponent.</summary>
    Restart
}

/// <summary>How the battles follow one another: "campaign" in Match.json.</summary>
/// <param name="AfterWin">After the player beats an opponent that is not the last.</param>
/// <param name="AfterLoss">After the player loses.</param>
/// <param name="AfterFinalWin">After the player beats the last opponent.</param>
internal sealed record CampaignRules(CampaignStep AfterWin, CampaignStep AfterLoss, CampaignStep AfterFinalWin)
{
    /// <summary>Checks that nothing asks for an opponent past the last.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These rules.</returns>
    /// <exception cref="InvalidDataException">A loss or the final win asks for the next opponent.</exception>
    public CampaignRules Validate(string file) =>
        AfterLoss != CampaignStep.Next && AfterFinalWin != CampaignStep.Next
            ? this
            : throw new InvalidDataException($"{file}: \"afterLoss\" and \"afterFinalWin\" must be Repeat or Restart.");
}

/// <summary>One kind of card.</summary>
/// <param name="Id">The name deck files use for the card.</param>
/// <param name="Name">The name shown on the card.</param>
/// <param name="Cost">The casting cost.</param>
/// <param name="Attack">The damage a creature deals when it attacks.</param>
/// <param name="Defense">The damage that destroys a creature.</param>
/// <param name="Type">Creature, unless the file says otherwise.</param>
/// <param name="Damage">The damage a spell does to one of the opponent's creatures.</param>
/// <param name="DefenseBonus">
/// The defense a spell adds to one of the caster's creatures until the caster's next turn.
/// </param>
/// <param name="Effect">The file describing a spell's animation, if it has one.</param>
/// <param name="Color">
/// The card's colour, naming a frame in Card/Frames.json. A card with no colour keeps the plain look.
/// </param>
/// <param name="Subtype">The kind of creature, shown after its type on a coloured card.</param>
/// <param name="Heal">The life a spell gives its caster.</param>
/// <param name="Draw">The cards a spell has its caster draw.</param>
/// <param name="Mana">The mana a spell adds to its caster's Mana Well, and to the mana they have now.</param>
/// <param name="Rarity">The card's rarity, one of those in Card/Rarities.json; none if the card has no rarity yet.</param>
internal sealed record CardDefinition(
    string Id, string Name, int Cost, int Attack = 0, int Defense = 0,
    CardType Type = CardType.Creature, int Damage = 0, int DefenseBonus = 0,
    string? Effect = null, string? Color = null, string? Subtype = null,
    int Heal = 0, int Draw = 0, int Mana = 0, string? Rarity = null)
{
    /// <summary>True for a ritual or an interrupt.</summary>
    public bool IsSpell => Type is CardType.Ritual or CardType.Interrupt;

    /// <summary>True for a spell that is cast on a creature: one that damages or gives defense.</summary>
    public bool NeedsTarget => Damage > 0 || DefenseBonus > 0;

    /// <summary>
    /// Compares what the card does with another card of the same name. A card printed in more than one set
    /// must play the same in each: only its art, frame, flavor text and animation may differ.
    /// </summary>
    /// <param name="other">The other print of the card.</param>
    /// <returns>The first thing that differs, or null if the two play the same.</returns>
    public string? DifferenceFrom(CardDefinition other) =>
        Cost != other.Cost ? "its cost"
        : Type != other.Type ? "its type"
        : Attack != other.Attack ? "its attack"
        : Defense != other.Defense ? "its defense"
        : Damage != other.Damage ? "its damage"
        : DefenseBonus != other.DefenseBonus ? "its defense bonus"
        : Heal != other.Heal ? "its heal"
        : Draw != other.Draw ? "its draw"
        : Mana != other.Mana ? "its mana"
        : Color != other.Color ? "its color"
        : Subtype != other.Subtype ? "its subtype"
        : null;

    /// <summary>Checks that the card has the numbers its type uses, and no others.</summary>
    /// <param name="file">The file naming the card, used in the error message.</param>
    /// <returns>This card.</returns>
    /// <exception cref="InvalidDataException">A number is missing or does not belong.</exception>
    public CardDefinition Validate(string file)
    {
        int effects = new[] { Damage, DefenseBonus, Heal, Draw, Mana }.Count(number => number > 0);
        bool noEffects = Damage == 0 && DefenseBonus == 0 && Heal == 0 && Draw == 0 && Mana == 0;
        if (Type is CardType.Charm or CardType.Relic)
            throw new InvalidDataException(
                $"{file}: card \"{Id}\" is a {Type.ToString().ToLowerInvariant()}, which has no rules yet. Use creature, ritual or interrupt.");

        bool valid = Type == CardType.Creature
            ? Defense > 0 && Attack >= 0 && noEffects
            : Attack == 0 && Defense == 0 && effects == 1
                && Damage >= 0 && DefenseBonus >= 0 && Heal >= 0 && Draw >= 0 && Mana >= 0;
        return valid && Cost >= 0
            ? this
            : throw new InvalidDataException(
                $"{file}: card \"{Id}\" needs a defense if it is a creature, or exactly one of damage, defenseBonus, heal, draw and mana if it is a ritual or interrupt.");
    }
}
/// <summary>All the cards of a game, or of any list of cards.</summary>
/// <param name="Cards">The cards.</param>
internal sealed record CardSet(CardDefinition[] Cards);

/// <summary>
/// A set file, such as AppData/Set/TheRogue/TheRogue.json. Every card in it has an id of its set's code, a hyphen, and
/// its name with underscores for spaces, such as <c>DRGN-Flint_Urchin</c>.
/// </summary>
/// <param name="Name">The set's name, such as "The Dragon".</param>
/// <param name="Code">The set's code: four capital letters or digits, such as "DRGN" or "ALPH".</param>
/// <param name="Cards">The cards the set prints.</param>
/// <param name="Icon">
/// The set's icon, an image in the set's folder, such as "Icon.png", drawn at the right of the type bar of its cards;
/// none, if the set has no icon.
/// </param>
internal sealed record SetFile(string Name, string Code, CardDefinition[] Cards, string? Icon = null)
{
    /// <summary>The id a card of this name has in a set with this code.</summary>
    /// <param name="code">The set code.</param>
    /// <param name="name">The card's name.</param>
    /// <returns>The code, a hyphen and the name with underscores for spaces.</returns>
    public static string IdFor(string code, string name) => $"{code}-{name.Replace(' ', '_')}";

    /// <summary>Checks the code and that every card's id follows from it and the card's name.</summary>
    /// <param name="file">The set file, used in error messages.</param>
    /// <returns>This set.</returns>
    /// <exception cref="InvalidDataException">The code is not four capital letters or digits, or an id does not match.</exception>
    public SetFile Validate(string file)
    {
        if (Code.Length != 4 || !Code.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9'))
            throw new InvalidDataException($"{file} has the set code \"{Code}\"; it must be four capital letters or digits.");
        foreach (CardDefinition card in Cards)
        {
            string expected = IdFor(Code, card.Name);
            if (card.Id != expected)
            {
                throw new InvalidDataException(
                    $"{file}: the card \"{card.Name}\" has the id \"{card.Id}\"; in set {Code} it must be \"{expected}\".");
            }
        }

        return this;
    }
}

/// <summary>One line of a deck list.</summary>
/// <param name="Card">The <see cref="CardDefinition.Id"/> of the card.</param>
/// <param name="Copies">How many of the card the deck holds.</param>
internal sealed record DeckEntry(string Card, int Copies);

/// <summary>A deck file, named by Match.json for a side.</summary>
/// <param name="Entries">The cards in the deck.</param>
internal sealed record DeckList(DeckEntry[] Entries)
{
    /// <summary>Turns the entries into cards.</summary>
    /// <param name="set">The cards the entries may name.</param>
    /// <param name="deckSize">The number of cards the deck must hold.</param>
    /// <param name="file">The deck file's name, used in error messages.</param>
    /// <param name="maxCopies">The most copies of one card allowed.</param>
    /// <returns>One item for every copy, in the order of the entries.</returns>
    /// <exception cref="InvalidDataException">
    /// An entry names an unknown or badly formed card, has no copies or too many, or the deck is the wrong size.
    /// </exception>
    public List<CardDefinition> Build(CardSet set, int deckSize, string file, int maxCopies = int.MaxValue)
    {
        var tooMany = Entries.GroupBy(entry => entry.Card)
            .FirstOrDefault(card => card.Sum(entry => entry.Copies) > maxCopies);
        if (tooMany is not null)
            throw new InvalidDataException($"{file} has more than {maxCopies} copies of \"{tooMany.Key}\".");

        List<CardDefinition> deck = [];
        foreach (DeckEntry entry in Entries)
        {
            CardDefinition card = Array.Find(set.Cards, c => c.Id == entry.Card)
                ?? throw new InvalidDataException($"{file} names an unknown card \"{entry.Card}\".");
            if (entry.Copies < 1)
                throw new InvalidDataException($"{file} needs at least one copy of \"{entry.Card}\".");
            deck.AddRange(Enumerable.Repeat(card.Validate(file), entry.Copies));
        }

        return deck.Count == deckSize
            ? deck
            : throw new InvalidDataException($"{file} has {deck.Count} cards; the rules ask for {deckSize}.");
    }
}
