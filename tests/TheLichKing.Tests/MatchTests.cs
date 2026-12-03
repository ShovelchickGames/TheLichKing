using Microsoft.Xna.Framework;
using TheLichKing;
using TheLichKing.Data;
using TheLichKing.Rules;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Tests the rules engine and the shipped card data.</summary>
public class MatchTests
{
    private static readonly CardDefinition Weak = new("weak", "Weak", Cost: 1, Attack: 1, Defense: 1);
    private static readonly CardDefinition Strong = new("strong", "Strong", Cost: 1, Attack: 3, Defense: 3);
    private static readonly CardDefinition Dear = new("dear", "Dear", Cost: 3, Attack: 5, Defense: 5);

    /// <summary>The rules most tests use.</summary>
    private static GameRules Rules => new(
        StartingLife: 20, BoardSlots: 5, OpeningHandSize: 7, MaxHandSize: 99, DeckSize: 40, MaxCopies: 40, ManaWellStart: 1,
        ManaWellIncrease: 1, CardsDrawnPerTurn: 1, CastingSpendsMana: false, FirstSide: FirstSide.Player,
        FirstSideDrawsOnFirstTurn: true, NewCardsCanAttack: true, DamageCarriesOver: false,
        DamageSpellsTarget: SpellTarget.Enemy, BonusSpellsTarget: SpellTarget.Own, ExcessDamageHitsPlayer: false,
        ManaRefills: ManaRefill.TurnEnd, DefenseBonusLasts: BonusDuration.UntilNextTurn, EmptyDeckLoses: true);

    /// <summary>Starts a game in which every card of a deck is the same.</summary>
    /// <param name="rules">The rules, or <see cref="Rules"/> if <see langword="null"/>.</param>
    /// <param name="player">The player's card, or the weak card if <see langword="null"/>.</param>
    /// <param name="opponent">The opponent's card, or the weak card if <see langword="null"/>.</param>
    /// <param name="deckSize">The number of cards in each deck.</param>
    /// <returns>The new game.</returns>
    private static Match NewMatch(GameRules? rules = null, CardDefinition? player = null,
        CardDefinition? opponent = null, int deckSize = 40) => new(
        rules ?? Rules,
        Enumerable.Repeat(player ?? Weak, deckSize),
        Enumerable.Repeat(opponent ?? Weak, deckSize),
        new Random(1));

    /// <summary>Battles until the turn passes or the game ends.</summary>
    /// <param name="match">The game.</param>
    /// <param name="discard">True to discard the first card in the End phase, if the hand is too big.</param>
    /// <returns>The attacks made.</returns>
    private static List<AttackResult> FinishTurn(Match match, bool discard = true)
    {
        match.BeginBattle();
        List<AttackResult> attacks = [];
        while (match.StepBattle() is { } attack)
        {
            attacks.Add(attack);
            if (match.Phase == TurnPhase.Over)
                break;
        }

        while (discard && match.Phase == TurnPhase.End)
            Assert.True(match.Discard(0));

        return attacks;
    }

    /// <summary>The opening hands are dealt and the first side draws.</summary>
    [Fact]
    public void StartDealsSevenThenTheFirstSideDraws()
    {
        Match match = NewMatch();

        Assert.Equal(8, match[Side.Player].Hand.Count);
        Assert.Equal(7, match[Side.Opponent].Hand.Count);
        Assert.Equal(32, match[Side.Player].Deck.Count);
        Assert.Equal(20, match[Side.Player].Life);
        Assert.Equal(1, match[Side.Player].ManaWell);
    }

    /// <summary>Each Mana Well rises only on its owner's turns.</summary>
    [Fact]
    public void EachSidesWellRisesOnItsOwnTurns()
    {
        Match match = NewMatch();
        FinishTurn(match);
        Assert.Equal(1, match[Side.Opponent].ManaWell);
        FinishTurn(match);

        Assert.Equal(Side.Player, match.Current);
        Assert.Equal(2, match[Side.Player].ManaWell);
        Assert.Equal(1, match[Side.Opponent].ManaWell);
    }

    /// <summary>A card waits until the well reaches its cost.</summary>
    [Fact]
    public void ACardCostingMoreThanTheWellCannotBeCast()
    {
        Match match = NewMatch(player: Dear);

        Assert.False(match.Cast(0, 0));
        FinishTurn(match);
        FinishTurn(match);
        FinishTurn(match);
        FinishTurn(match);
        Assert.True(match.Cast(0, 0));
    }

    /// <summary>A second cast depends on whether casting spends mana.</summary>
    /// <param name="spends">Whether casting spends mana.</param>
    /// <param name="secondCastAllowed">Whether a second card can then be cast.</param>
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TheWellIsALimitUnlessCastingSpendsIt(bool spends, bool secondCastAllowed)
    {
        Match match = NewMatch(Rules with { CastingSpendsMana = spends });

        Assert.True(match.Cast(0, 0));
        Assert.Equal(secondCastAllowed, match.Cast(0, 1));
    }

    /// <summary>Casting into a full or missing slot is refused.</summary>
    [Fact]
    public void AnOccupiedSlotCannotBeUsed()
    {
        Match match = NewMatch();

        Assert.True(match.Cast(0, 2));
        Assert.False(match.Cast(0, 2));
        Assert.False(match.Cast(0, 5));
    }

    /// <summary>Unblocked cards attack in slot order and take life.</summary>
    [Fact]
    public void AnUnblockedCardReducesLife()
    {
        Match match = NewMatch(player: Strong);
        match.Cast(0, 0);
        match.Cast(0, 4);

        List<AttackResult> attacks = FinishTurn(match);

        Assert.Equal([0, 4], attacks.Select(a => a.Slot));
        Assert.Equal(14, match[Side.Opponent].Life);
    }

    /// <summary>A destroyed blocker is discarded and protects its side's life.</summary>
    [Fact]
    public void ABlockerTakesAllTheDamageAndIsDiscardedWhenItReachesItsDefense()
    {
        Match match = NewMatch(player: Strong, opponent: Weak);
        FinishTurn(match);
        match.Cast(0, 1);
        FinishTurn(match); // the weak card hits the player for 1
        match.Cast(0, 1);

        AttackResult attack = Assert.Single(FinishTurn(match));

        Assert.True(attack.BlockerDestroyed);
        Assert.Equal(20, match[Side.Opponent].Life);
        Assert.Null(match[Side.Opponent].CardAt(1));
        Assert.Equal([Weak], match[Side.Opponent].Discard);
        Assert.Equal(Strong, match[Side.Player].CardAt(1));
    }

    /// <summary>A weak attack leaves the blocker in place.</summary>
    [Fact]
    public void ABlockerSurvivesDamageBelowItsDefense()
    {
        Match match = NewMatch(player: Weak, opponent: Strong);
        FinishTurn(match);
        match.Cast(0, 0);
        FinishTurn(match);
        match.Cast(0, 0);

        AttackResult attack = Assert.Single(FinishTurn(match));

        Assert.False(attack.BlockerDestroyed);
        Assert.Equal(Strong, match[Side.Opponent].CardAt(0));
        Assert.Equal(20, match[Side.Opponent].Life);
    }

    /// <summary>A new card does not attack when the rules forbid it.</summary>
    [Fact]
    public void NewCardsWaitATurnWhenTheRulesSaySo()
    {
        Match match = NewMatch(Rules with { NewCardsCanAttack = false });
        match.Cast(0, 0);

        Assert.Empty(FinishTurn(match));
        FinishTurn(match);
        Assert.Single(FinishTurn(match));
    }

    /// <summary>Spent mana comes back when the turn ends, not at the next one.</summary>
    [Fact]
    public void SpentManaReturnsAtTheEndOfTheTurn()
    {
        Match match = NewMatch(Rules with { CastingSpendsMana = true });
        match.Cast(0, 0);
        Assert.Equal(0, match[Side.Player].Mana);

        FinishTurn(match);

        Assert.Equal(1, match[Side.Player].Mana);
    }

    /// <summary>Damage stays on a card until enough has built up to destroy it.</summary>
    [Fact]
    public void DamageCarriesOverUntilTheCardIsDestroyed()
    {
        // The player's card hits for 1; the opponent's takes 3.
        var tough = new CardDefinition("tough", "Tough", Cost: 1, Attack: 0, Defense: 3);
        Match match = NewMatch(Rules with { DamageCarriesOver = true }, player: Weak, opponent: tough);
        FinishTurn(match);
        match.Cast(0, 0); // the opponent's tough card
        FinishTurn(match);
        match.Cast(0, 0); // the player's weak card

        Assert.False(Assert.Single(FinishTurn(match)).BlockerDestroyed);
        Assert.Equal(2, match[Side.Opponent].DefenseAt(0));
        FinishTurn(match);
        Assert.False(Assert.Single(FinishTurn(match)).BlockerDestroyed);
        Assert.Equal(1, match[Side.Opponent].DefenseAt(0));
        FinishTurn(match);
        Assert.True(Assert.Single(FinishTurn(match)).BlockerDestroyed);
        Assert.Null(match[Side.Opponent].CardAt(0));
    }

    /// <summary>A random first side can be either.</summary>
    [Fact]
    public void ARandomFirstSideCanBeEither()
    {
        var firsts = Enumerable.Range(0, 20).Select(seed => new Match(Rules with { FirstSide = FirstSide.Random },
            Enumerable.Repeat(Weak, 40), Enumerable.Repeat(Weak, 40), new Random(seed)).Current);

        Assert.Equal([Side.Player, Side.Opponent], firsts.Distinct().Order());
    }

    private static readonly CampaignRules Usual =
        new(CampaignStep.Next, CampaignStep.Restart, CampaignStep.Restart);

    /// <summary>A win moves on to the next opponent; a loss or the last win starts over.</summary>
    [Fact]
    public void TheCampaignAdvancesOnAWin()
    {
        var campaign = new Campaign(2, Usual);
        Assert.True(campaign.HasNextBattle(Side.Player));
        Assert.False(campaign.HasNextBattle(Side.Opponent));

        campaign.Finish(Side.Player);
        Assert.Equal(1, campaign.Opponent);
        Assert.False(campaign.HasNextBattle(Side.Player));
        campaign.Finish(Side.Opponent);
        Assert.Equal(0, campaign.Opponent);

        campaign.Finish(Side.Player);
        campaign.Finish(Side.Player);
        Assert.Equal(0, campaign.Opponent);
    }

    /// <summary>A spell damages an opposing creature, then goes to the discard pile.</summary>
    [Fact]
    public void ASpellDamagesAnEnemyCreature()
    {
        var bolt = new CardDefinition("bolt", "Bolt", Cost: 1, Type: CardType.Ritual, Damage: 2);
        var tough = new CardDefinition("tough", "Tough", Cost: 1, Attack: 0, Defense: 3);
        Match match = NewMatch(Rules with { DamageCarriesOver = true }, player: bolt, opponent: tough);
        Assert.False(match.CanCast(0)); // nothing to hit yet
        FinishTurn(match);
        match.Cast(0, 2);
        FinishTurn(match);

        Assert.False(match.Cast(0, 0)); // an empty slot
        Assert.True(match.Cast(0, 2));
        Assert.False(match.LastSpell!.Destroyed);
        Assert.Equal(1, match[Side.Opponent].DefenseAt(2));
        Assert.Equal(20, match[Side.Opponent].Life);
        Assert.Null(match[Side.Player].CardAt(2));
        Assert.True(match.Cast(0, 2));
        Assert.True(match.LastSpell!.Destroyed);
        Assert.Equal([tough], match[Side.Opponent].Discard);
        Assert.Equal([bolt, bolt], match[Side.Player].Discard);
    }

    /// <summary>A defensive spell lasts until its caster's next turn; a creature then needs 1 defense left.</summary>
    /// <param name="defense">The shielded creature's printed defense.</param>
    /// <param name="left">The defense expected once the shield ends; 0 if the creature dies.</param>
    [Theory]
    [InlineData(4, 1)]
    [InlineData(3, 0)]
    public void AShieldLastsUntilItsSidesNextTurn(int defense, int left)
    {
        var guard = new CardDefinition("guard", "Guard", Cost: 1, Attack: 0, Defense: defense);
        var shield = new CardDefinition("shield", "Shield", Cost: 1, Type: CardType.Ritual, DefenseBonus: 2);
        CardDefinition[] mixed = [.. Enumerable.Range(0, 40).Select(i => i % 2 == 0 ? guard : shield)];
        var match = new Match(Rules with { DamageCarriesOver = true }, mixed, Enumerable.Repeat(Strong, 40),
            new Random(1));
        int Find(CardDefinition card) => match[Side.Player].Hand.ToList().IndexOf(card);
        Assert.False(match.CanCast(Find(shield))); // none of its own to shield
        match.Cast(Find(guard), 0);
        Assert.Equal(Side.Player, match.TargetSide(Find(shield)));
        Assert.True(match.Cast(Find(shield), 0));
        Assert.True(match.Cast(Find(shield), 0));
        Assert.Equal(defense + 4, match[Side.Player].DefenseAt(0));

        FinishTurn(match);
        match.Cast(0, 0); // a 3 attack opposite, which waits for the opponent's turn to end
        AttackResult attack = Assert.Single(FinishTurn(match), a => a.Attacker == Side.Opponent);

        Assert.False(attack.BlockerDestroyed);
        // The shield is gone, and the 3 damage stays: the creature lives only with 1 or more left.
        Assert.Equal(left, match[Side.Player].DefenseAt(0));
        Assert.Equal(left > 0, match[Side.Player].CardAt(0) is not null);
        Assert.Equal(left == 0, match[Side.Player].Discard.Contains(guard));
    }

    /// <summary>Writes a set file in its own folder, <c>Set/Name/Name.json</c>.</summary>
    /// <param name="sets">The Set folder.</param>
    /// <param name="name">The set's folder and file name.</param>
    /// <param name="json">The set file's text.</param>
    private static void WriteSetFile(string sets, string name, string json)
    {
        Directory.CreateDirectory(Path.Combine(sets, name));
        File.WriteAllText(Path.Combine(sets, name, name + ".json"), json);
    }

    /// <summary>Alpha carries over only color, type, cost and attack/defense, and shares no card name with a set other than its reprint, Beta.</summary>
    [Fact]
    public void AlphaHasItsOwnCards()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        SetFile alpha = data.Load<SetFile>("Set/Alpha/Alpha.json").Validate("Set/Alpha/Alpha.json");
        Assert.Equal(("Alpha", "ALPH"), (alpha.Name, alpha.Code));
        Assert.Equal(276, alpha.Cards.Length);
        Assert.All(alpha.Cards, card => Assert.StartsWith("ALPH-", card.Id));
        Assert.Contains(alpha.Cards, card => card.Color == "Purple");

        var others = new HashSet<string>(
            Directory.GetDirectories(Path.Combine(AppContext.BaseDirectory, "AppData", "Set"))
                .Select(Path.GetFileName)
                .Where(name => name is not ("Alpha" or "Beta"))
                .SelectMany(name => data.Load<SetFile>($"Set/{name}/{name}.json").Cards)
                .Select(card => card.Name));
        Assert.DoesNotContain(alpha.Cards, card => others.Contains(card.Name));
    }

    /// <summary>
    /// Beta reprints every Alpha card under the same name and numbers, plus one card of its own, and gives each
    /// card a rarity from the official list.
    /// </summary>
    [Fact]
    public void BetaReprintsAlphaWithOneNewCardAndRarities()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        SetFile alpha = data.Load<SetFile>("Set/Alpha/Alpha.json");
        SetFile beta = data.Load<SetFile>("Set/Beta/Beta.json").Validate("Set/Beta/Beta.json");
        Assert.Equal(("Beta", "BETA"), (beta.Name, beta.Code));
        Assert.Equal(277, beta.Cards.Length);
        Assert.All(beta.Cards, card => Assert.StartsWith("BETA-", card.Id));
        Assert.Equal(["Common", "Rare", "Uncommon"], beta.Cards.Select(card => card.Rarity!).Distinct().Order());

        // Each Alpha card is in Beta with the same numbers; the loader enforces this for every same-named pair.
        foreach (CardDefinition card in alpha.Cards)
            Assert.Null(card.DifferenceFrom(beta.Cards.Single(other => other.Name == card.Name)));
        Assert.Equal(["Ward the Eclipse"], beta.Cards.Select(card => card.Name).Except(alpha.Cards.Select(card => card.Name)));
        Assert.Equal(beta.Cards.Length, data.LoadSets().Cards.Count(card => card.Id.StartsWith("BETA-")));
        Assert.Contains(beta.Cards, card => card.Color == "Purple");
        Assert.Contains(data.LoadSetIcons(), icon => icon.Key == "BETA");
    }

    /// <summary>The player, Shagobeth, plays a deck of forty purple cards from Beta, with no more than three of one.</summary>
    [Fact]
    public void ShagobethPlaysAPurpleBetaDeck()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        GameRules rules = data.Load<GameRules>("Rules/Rules.json");
        MatchSettings setup = data.Load<MatchSettings>("Match.json");
        Assert.Equal("Actor/Shagobeth/Shagobeth.json", setup.Player.Character);
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "AppData", setup.Player.Portrait)));
        List<CardDefinition> deck = data.LoadDeck(setup.Player, rules);
        Assert.Equal(40, deck.Count);
        Assert.All(deck, card => Assert.StartsWith("BETA-", card.Id));
        Assert.All(deck, card => Assert.Equal("Purple", card.Color));
        Assert.True(deck.GroupBy(card => card.Id).All(group => group.Count() <= 3));
        Assert.InRange(deck.Count(card => card.Type == CardType.Creature), 20, 30);
        Assert.Contains(deck, card => card.Type == CardType.Interrupt);
    }

    /// <summary>Every set file joins one library, and a set code may be used only once.</summary>
    [Fact]
    public void SetsAreCombinedAndRepeatedCodesRejected()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string sets = Directory.CreateDirectory(Path.Combine(root, "Set")).FullName;
            static string Set(string code, string card) =>
                $$"""{ "name": "S", "code": "{{code}}", "cards": [ { "id": "{{code}}-{{card}}", "name": "{{card}}", "cost": 1, "defense": 1 } ] }""";
            WriteSetFile(sets, "One", Set("AAAA", "Alpha"));
            WriteSetFile(sets, "Two", Set("BBBB", "Beta"));
            using var data = new GameData(root);

            Assert.Equal(["AAAA-Alpha", "BBBB-Beta"], data.LoadSets().Cards.Select(card => card.Id).Order(StringComparer.Ordinal));
            WriteSetFile(sets, "Two", Set("AAAA", "Beta"));
            Assert.Throws<InvalidDataException>(() => data.LoadSets());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A set's icon is found in the set's folder by the set's code; a missing icon file is rejected.</summary>
    [Fact]
    public void SetIconsAreFoundInTheSetFolder()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string sets = Directory.CreateDirectory(Path.Combine(root, "Set")).FullName;
            static string Set(string code, string icon) =>
                $$"""{ "name": "S", "code": "{{code}}", {{icon}} "cards": [ { "id": "{{code}}-A", "name": "A", "cost": 1, "defense": 1 } ] }""";
            WriteSetFile(sets, "One", Set("AAAA", "\"icon\": \"Icon.png\","));
            WriteSetFile(sets, "Two", Set("BBBB", ""));
            using var data = new GameData(root);

            Assert.Throws<InvalidDataException>(() => data.LoadSetIcons());
            File.WriteAllBytes(Path.Combine(sets, "One", "Icon.png"), []);
            Assert.Equal(new Dictionary<string, string> { ["AAAA"] = "Set/One/Icon.png" }, data.LoadSetIcons());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A card's art is the image named for its id in its set's folder.</summary>
    [Fact]
    public void CardArtIsFoundInTheSetFolderByCardId()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string sets = Directory.CreateDirectory(Path.Combine(root, "Set")).FullName;
            WriteSetFile(sets, "One", """{ "name": "S", "code": "AAAA", "cards": [] }""");
            File.WriteAllBytes(Path.Combine(sets, "One", "AAAA-Alpha.png"), []);
            using var data = new GameData(root);

            Assert.Equal(new Dictionary<string, string> { ["AAAA-Alpha"] = "Set/One/AAAA-Alpha.png" }, data.LoadCardArt());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A mob's own cards join the library, and an id repeated in a set and a mob is rejected.</summary>
    [Fact]
    public void MobCardsJoinTheLibraryAndRepeatedIdsAreRejected()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string sets = Directory.CreateDirectory(Path.Combine(root, "Set")).FullName;
            string mob = Directory.CreateDirectory(Path.Combine(root, "Mob", "Imps")).FullName;
            WriteSetFile(sets, "One",
                """{ "name": "S", "code": "AAAA", "cards": [ { "id": "AAAA-N", "name": "N", "cost": 1, "defense": 1 } ] }""");
            static string Imps(string id) => $$"""
                { "name": "Imps", "description": "d",
                  "cards": [ { "id": "{{id}}", "name": "I", "cost": 1, "defense": 1, "color": "Purple" } ] }
                """;
            File.WriteAllText(Path.Combine(mob, "Imps.json"), Imps("imp"));
            using var data = new GameData(root);

            Assert.Equal(["AAAA-N", "imp"], data.LoadSets().Cards.Select(card => card.Id).Order(StringComparer.Ordinal));
            File.WriteAllText(Path.Combine(mob, "Imps.json"), Imps("AAAA-N"));
            Assert.Throws<InvalidDataException>(() => data.LoadSets());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>Interrupts wait on the stack and resolve newest first, and one whose creature is gone fizzles.</summary>
    [Fact]
    public void InterruptsResolveNewestFirstAndFizzleWithoutTheirCreature()
    {
        var shield = new CardDefinition("shield", "Shield", 1, Type: CardType.Interrupt, DefenseBonus: 2);
        var bolt = new CardDefinition("bolt", "Bolt", 1, Type: CardType.Interrupt, Damage: 9);
        Match all = NewMatch(player: shield);
        // An interrupt cannot be cast as a ritual.
        Assert.False(all.CanCast(0));

        // Each side puts a creature down, then the player casts two interrupts on the opponent's turn.
        Match game = NewMatch(player: Strong, opponent: Weak);
        game.Cast(0, 0);
        FinishTurn(game);
        game.Cast(0, 0);
        PlayerState player = game[Side.Player];
        PlayerState opponent = game[Side.Opponent];
        Assert.NotNull(player.CardAt(0));
        Assert.NotNull(opponent.CardAt(0));

        var hand = (List<CardDefinition>)typeof(PlayerState)
            .GetField("_hand", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(player)!;
        hand.AddRange([shield, bolt]);
        // The opponent's turn: the player answers with interrupts on the opponent's turn.
        Assert.Equal(Side.Opponent, game.Current);
        Assert.True(game.CanCastInterrupt(Side.Player, hand.IndexOf(shield)));
        Assert.True(game.CastInterrupt(Side.Player, hand.IndexOf(shield), 0));
        Assert.True(game.CastInterrupt(Side.Player, hand.IndexOf(bolt), 0));
        Assert.Equal(2, game.Stack.Count);

        // Last in, first out: the bolt hits first and destroys the opponent's creature, then the shield
        // gives its defense to the player's creature.
        SpellResult first = game.ResolveStack()!;
        Assert.Equal("bolt", first.Spell.Id);
        Assert.True(first.Destroyed);
        Assert.Null(opponent.CardAt(0));
        SpellResult second = game.ResolveStack()!;
        Assert.Equal("shield", second.Spell.Id);
        Assert.Equal(2, player.Bonus[0]);
        Assert.Null(game.ResolveStack());
        Assert.Contains(bolt, player.Discard);
    }

    /// <summary>A spell with no target heals, draws or raises the well.</summary>
    [Fact]
    public void SpellsWithoutATargetHealDrawAndRaiseTheWell()
    {
        var heal = new CardDefinition("heal", "Heal", 0, Type: CardType.Ritual, Heal: 4);
        var draw = new CardDefinition("draw", "Draw", 0, Type: CardType.Ritual, Draw: 2);
        var grow = new CardDefinition("grow", "Grow", 0, Type: CardType.Ritual, Mana: 1);
        Match match = new(Rules, [heal, draw, grow, .. Enumerable.Repeat(Weak, 37)], Enumerable.Repeat(Weak, 40),
            new Random(1));
        PlayerState player = match[Side.Player];
        var hand = (List<CardDefinition>)typeof(PlayerState)
            .GetField("_hand", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(player)!;
        hand.Clear();
        hand.AddRange([heal, draw, grow]);
        int deck = player.Deck.Count;

        Assert.True(match.CanCastAt(0, 0));
        Assert.True(match.Cast(0, 0));
        Assert.Equal(24, player.Life);
        Assert.True(match.Cast(0, 0));
        Assert.Equal(deck - 2, player.Deck.Count);
        int well = player.ManaWell;
        Assert.True(match.Cast(hand.IndexOf(grow), 0));
        Assert.Equal(well + 1, player.ManaWell);
    }

    /// <summary>A card needs exactly one effect to be valid.</summary>
    [Fact]
    public void ASpellNeedsExactlyOneEffect()
    {
        Assert.Throws<InvalidDataException>(() =>
            new CardDefinition("x", "X", 1, Type: CardType.Interrupt, Damage: 1, Heal: 1).Validate("f"));
        Assert.Throws<InvalidDataException>(() => new CardDefinition("x", "X", 1, Type: CardType.Ritual).Validate("f"));
        new CardDefinition("x", "X", 1, Type: CardType.Interrupt, Draw: 1).Validate("f");
    }

    /// <summary>A deck may not hold more copies of a card than the rules allow.</summary>
    [Fact]
    public void TooManyCopiesAreRejected()
    {
        var set = new CardSet([Weak]);

        Assert.Throws<InvalidDataException>(
            () => new DeckList([new("weak", 3), new("weak", 2)]).Build(set, 5, "d.json", maxCopies: 4));
    }

    /// <summary>
    /// The shipped library is The Rogue (150 cards, 50 each of White, Blue and Green), The Dragon (reprints of those 150 and 50 new Red cards) plus the Rats', Zombies', Bats', Hags', Kobolds', Ogres', Skeletons' and Skeleton Warriors', Blue, Green, Purple, Red and Rainbow Slimes' and Spiders'
    /// own cards, and every deck is made of one color.
    /// </summary>
    [Fact]
    public void TheShippedSetAndDecksAreAsDesigned()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        GameRules rules = data.Load<GameRules>("Rules/Rules.json");
        CardSet library = data.LoadSets();
        Assert.Equal(1043, library.Cards.Length);
        Assert.Equal(1043, library.Cards.Select(card => card.Id).Distinct().Count());
        Assert.All(library.Cards, card => card.Validate("library"));

        CardFrameSettings frames = data.Load<CardFrameSettings>("Card/Frames.json");
        Assert.All(library.Cards, card => Assert.Contains(card.Color!, frames.Frames.Keys));

        SetFile rogueFile = data.Load<SetFile>("Set/TheRogue/TheRogue.json").Validate("Set/TheRogue/TheRogue.json");
        SetFile dragonFile = data.Load<SetFile>("Set/TheDragon/TheDragon.json").Validate("Set/TheDragon/TheDragon.json");
        Assert.Equal(("The Rogue", "RGUE"), (rogueFile.Name, rogueFile.Code));
        Assert.Equal(("The Dragon", "DRGN"), (dragonFile.Name, dragonFile.Code));
        CardSet alpha = new(rogueFile.Cards);
        CardSet reds = new([.. dragonFile.Cards.Where(card => card.Color == "Red")]);
        Assert.Equal(150, alpha.Cards.Length);
        Assert.Equal(200, dragonFile.Cards.Length);
        Assert.Equal(50, reds.Cards.Length);

        // The Dragon reprints every card of The Rogue, the same card with another set's id.
        foreach (CardDefinition card in alpha.Cards)
        {
            CardDefinition reprint = Assert.Single(dragonFile.Cards, other => other.Name == card.Name);
            Assert.Null(reprint.DifferenceFrom(card));
            Assert.NotEqual(card.Id, reprint.Id);
        }

        foreach ((string color, CardSet set) in new[] { ("White", alpha), ("Blue", alpha), ("Green", alpha), ("Red", reds) })
        {
            CardDefinition[] mine = [.. set.Cards.Where(card => card.Color == color)];
            Assert.Equal(50, mine.Length);
            Assert.Equal(28, mine.Count(card => card.Type == CardType.Creature));
            Assert.Equal(12, mine.Count(card => card.Type == CardType.Ritual));
            Assert.Equal(10, mine.Count(card => card.Type == CardType.Interrupt));
        }

        (string Character, string Color)[] decks =
        [
            ("Actor/SirRoderick/SirRoderick.json", "White"),
            ("Actor/Mordenhalden/Mordenhalden.json", "Blue"),
            ("Actor/Abbazagorath/Abbazagorath.json", "Red"),
            ("Actor/Shagobeth/Shagobeth.json", "Purple"),
            ("Mob/Rats/Rats.json", "Purple"),
            ("Mob/Zombies/Zombies.json", "Purple"),
            ("Mob/Bats/Bats.json", "Purple"),
            ("Mob/Hags/Hags.json", "Purple and Red"),
            ("Mob/Kobolds/Kobolds.json", "Red"),
            ("Mob/Ogres/Ogres.json", "Purple and Green"),
            ("Mob/Skeletons/Skeletons.json", "Purple"),
            ("Mob/SkeletonWarriors/SkeletonWarriors.json", "Purple and Red"),
            ("Mob/SlimeBlue/SlimeBlue.json", "Blue"),
            ("Mob/SlimeGreen/SlimeGreen.json", "Green"),
            ("Mob/SlimePurple/SlimePurple.json", "Purple"),
            ("Mob/SlimeRed/SlimeRed.json", "Red"),
            ("Mob/SlimeRainbow/SlimeRainbow.json", "Purple and Red and White and Blue and Green"),
            ("Mob/Spiders/Spiders.json", "Purple and Green and Red"),
        ];
        foreach ((string character, string color) in decks)
        {
            List<CardDefinition> deck = data.LoadDeck(new SideSettings(character, ""), rules);
            Assert.Equal(40, deck.Count);
            Assert.All(deck, card => Assert.Contains(card.Color!, color.Split(" and ")));
        }
    }

    /// <summary>
    /// The same card name in two sets is one card, so it must play the same; ids must follow the set code and
    /// name, and codes must be four distinct capitals.
    /// </summary>
    [Fact]
    public void ACardInSeveralSetsIsTheSameCard()
    {
        string root = Path.Combine(Path.GetTempPath(), "lichking-sets-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Set"));
        static string Card(string code, string name, int attack, string? color = "Red") =>
            $"{{ \"id\": \"{code}-{name.Replace(' ', '_')}\", \"name\": \"{name}\", \"cost\": 1, \"attack\": {attack}, \"defense\": 1, \"color\": \"{color}\" }}";
        void Write(string file, string name, string code, params string[] cards) => WriteSetFile(
            Path.Combine(root, "Set"), Path.GetFileNameWithoutExtension(file),
            $"{{ \"name\": \"{name}\", \"code\": \"{code}\", \"cards\": [ {string.Join(", ", cards)} ] }}");
        try
        {
            Write("A.json", "Set A", "AAAA", Card("AAAA", "Flint Urchin", 1));
            Write("B.json", "Set B", "BBBB", Card("BBBB", "Flint Urchin", 1), Card("BBBB", "Spark Runner", 2));
            using (var data = new GameData(root))
            {
                // A reprint is a second card in the library with its own id.
                Assert.Equal(["AAAA-Flint_Urchin", "BBBB-Flint_Urchin", "BBBB-Spark_Runner"],
                    data.LoadSets().Cards.Select(card => card.Id).Order(StringComparer.Ordinal));
            }

            // The same name with different attack is a different card, which is an error.
            Write("B.json", "Set B", "BBBB", Card("BBBB", "Flint Urchin", 3));
            using (var data = new GameData(root))
            {
                string message = Assert.Throws<InvalidDataException>(() => data.LoadSets()).Message;
                Assert.Contains("B.json", message);
                Assert.Contains("attack", message);
            }

            // A wrong id, a bad code and a repeated code each name the file.
            Write("B.json", "Set B", "BBBB", "{ \"id\": \"flint-urchin\", \"name\": \"Flint Urchin\", \"cost\": 1, \"attack\": 1, \"defense\": 1 }");
            using (var data = new GameData(root))
                Assert.Contains("BBBB-Flint_Urchin", Assert.Throws<InvalidDataException>(() => data.LoadSets()).Message);
            Write("B.json", "Set B", "Bb", Card("Bb", "Spark Runner", 2));
            using (var data = new GameData(root))
                Assert.Contains("four capital", Assert.Throws<InvalidDataException>(() => data.LoadSets()).Message);
            Write("B.json", "Set B", "AAAA", Card("AAAA", "Spark Runner", 2));
            using (var data = new GameData(root))
                Assert.Contains("already used", Assert.Throws<InvalidDataException>(() => data.LoadSets()).Message);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A mob's own colors are separate from its cards' colors, and each must name a frame.</summary>
    [Fact]
    public void MobColorsNameFrames()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        string[] frames = [.. data.Load<CardFrameSettings>("Card/Frames.json").Frames.Keys];
        foreach ((string name, string[] colors) in new (string, string[])[]
            {
                ("Bats", ["Purple"]), ("Hags", ["Purple"]), ("Kobolds", ["Red"]), ("Ogres", ["Red"]),
                ("Rats", ["Purple", "Red"]), ("Skeletons", ["Purple"]), ("SkeletonWarriors", ["Purple"]),
                ("SlimeBlue", ["Blue"]), ("SlimeGreen", ["Green"]), ("SlimePurple", ["Purple"]),
                ("SlimeRainbow", ["Red"]), ("SlimeRed", ["Red"]), ("Spiders", ["Green"]), ("Zombies", ["Purple", "Red", "Green", "Blue", "White"]),
            })
        {
            string file = $"Mob/{name}/{name}.json";
            Assert.Equal(colors, data.Load<CharacterData>(file).Validate(file, frames).Colors);
        }

        foreach (string file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "AppData", "Actor"), "*.json", SearchOption.AllDirectories))
        {
            string relative = Path.GetRelativePath(Path.Combine(AppContext.BaseDirectory, "AppData"), file);
            data.Load<CharacterData>(relative).Validate(relative, frames);
        }

        var mob = new CharacterData("Mob", "A mob.", Colors: ["Purple", "Mauve"]);
        Assert.Contains("Mauve", Assert.Throws<InvalidDataException>(() => mob.Validate("m.json", frames)).Message);
        Assert.Throws<InvalidDataException>(() => (mob with { Colors = [] }).Validate("m.json", frames));
        Assert.Throws<InvalidDataException>(() => (mob with { Colors = ["Red", "Red"] }).Validate("m.json", frames));
        CharacterData plain = mob with { Colors = null };
        Assert.Same(plain, plain.Validate("m.json", frames));
    }

    /// <summary>Every colour with a card frame has a portrait ring colour.</summary>
    [Fact]
    public void EveryFrameColorHasARingColor()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        BoardSettings board = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        string[] frames = [.. data.Load<CardFrameSettings>(board.CardFrames).Frames.Keys];
        Assert.All(frames, color => Assert.Contains(color, board.Style.PortraitRing.Colors.Keys));
    }

    /// <summary>Every effect a card names loads, and its assets exist.</summary>
    [Fact]
    public void ShippedSpellEffectsLoad()
    {
        string root = Path.Combine(AppContext.BaseDirectory, "AppData");
        using var data = new GameData(root);
        var cards = data.LoadSets().Cards;
        string[] files = [.. cards.Select(card => card.Effect).OfType<string>()];

        Assert.Contains("Effects/Fireball/Fireball.json", files);
        Assert.Contains("Effects/Zap/Zap.json", files);
        Assert.Contains("Effects/LightningBolt/LightningBolt.json", files);
        foreach (string file in files)
        {
            SpellEffect effect = data.Load<SpellEffect>(file);
            Assert.True(effect.FlightSeconds > 0 && effect.ExplosionSeconds > 0, file);
            Assert.True(effect.Projectile is not null || effect.ElectricArc is not null, file);
            if (effect.ElectricArc is { } arc)
            {
                Assert.InRange(arc.LengthFraction, float.Epsilon, 1);
                Assert.True(arc.Width > 0 && arc.ImpactRadius > 0, file);
                Assert.InRange(arc.BranchDepth, 0, 2);
                string sound = Assert.IsType<string>(effect.ImpactSound);
                Assert.True(File.Exists(Path.Combine(root, sound)), sound);
            }

            string?[] images = [effect.Projectile?.Image, effect.Trail?.Image, effect.Sparks?.Image,
                .. effect.Bursts.Select(burst => burst.Image)];
            Assert.All(images.OfType<string>(), image => Assert.True(File.Exists(Path.Combine(root, image)), image));
        }
    }

    /// <summary>A card must have the numbers its type uses.</summary>
    [Fact]
    public void ACardMissingItsNumbersIsRejected()
    {
        Assert.Throws<InvalidDataException>(() => new CardDefinition("c", "C", Cost: 1).Validate("c.json"));
        Assert.Throws<InvalidDataException>(
            () => new CardDefinition("s", "S", Cost: 1, Type: CardType.Ritual).Validate("c.json"));
    }

    /// <summary>The official rarities come from data, rarest last, and a card may only name one of them.</summary>
    [Fact]
    public void RaritiesComeFromDataAndACardMayOnlyNameOne()
    {
        using (var shipped = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData")))
        {
            Assert.Equal(["Common", "Uncommon", "Rare", "Epic"], shipped.LoadRarities().Rarities.Select(style => style.Name));
        }

        string root = Path.Combine(Path.GetTempPath(), "lichking-rarity-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "Set"));
        Directory.CreateDirectory(Path.Combine(root, "Card"));
        File.WriteAllText(Path.Combine(root, "Card", "Rarities.json"),
            "{ \"outlineWidth\": 0, \"glowRadius\": 0, \"rarities\": [ { \"name\": \"Common\", \"color\": \"#2B2B2B\" }, { \"name\": \"Rare\", \"color\": \"#D4A63A\" } ] }");
        static string Cards(string rarity) =>
            $"{{ \"name\": \"A\", \"code\": \"AAAA\", \"cards\": [ {{ \"id\": \"AAAA-Imp\", \"name\": \"Imp\", \"cost\": 1, \"defense\": 1, \"rarity\": \"{rarity}\" }} ] }}";
        try
        {
            WriteSetFile(Path.Combine(root, "Set"), "A", Cards("Rare"));
            using (var data = new GameData(root))
                Assert.Equal("Rare", data.LoadSets().Cards.Single().Rarity);

            WriteSetFile(Path.Combine(root, "Set"), "A", Cards("Mythic"));
            using (var data = new GameData(root))
            {
                string message = Assert.Throws<InvalidDataException>(() => data.LoadSets()).Message;
                Assert.Contains("Set/A/A.json", message);
                Assert.Contains("Mythic", message);
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// The shipped rarities have the agreed colours, and a set icon is painted in them: filled, outlined just inside
    /// its edge, shaded from top to bottom, with a glow outside it only where the rarity has one.
    /// </summary>
    [Fact]
    public void ARarityPaintsTheSetIconInItsColours()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        RaritySettings rarities = data.LoadRarities();
        Assert.Equal(
            [new Color(0x2B, 0x2B, 0x2B), new Color(0xB8, 0xC4, 0xCC), new Color(0xD4, 0xA6, 0x3A), new Color(0xE2, 0x57, 0x2B)],
            rarities.Rarities.Select(style => style.Color));
        Assert.Equal(new Color(0xE6, 0xE6, 0xE6), rarities.Rarities[0].Outline);
        Assert.All(rarities.Rarities.Skip(1), style => Assert.Equal(new Color(0x1E, 0x1E, 0x1E), style.Outline));
        Assert.Equal(0, rarities.Rarities[0].Gradient);
        Assert.All(rarities.Rarities.Skip(1), style => Assert.True(style.Gradient > 0));
        Assert.Equal(["Epic"], rarities.Rarities.Where(style => style.Glow is not null).Select(style => style.Name));

        // A solid 40x40 square icon.
        const int size = 40;
        Color[] square = Enumerable.Repeat(Color.White, size * size).ToArray();
        int pad = RarityIcon.Padding(size, rarities);
        int canvas = size + 2 * pad;
        Color At(Color[] pixels, int x, int y) => pixels[(y + pad) * canvas + x + pad];
        foreach (RarityStyle style in rarities.Rarities)
        {
            Color[] painted = RarityIcon.Paint(square, size, rarities, style);
            Assert.Equal(canvas * canvas, painted.Length);
            Assert.Equal(255, At(painted, 20, 20).A);
            // The edge is the outline's colour, the middle is the fill's (lightened at the top, darkened at the bottom).
            Assert.InRange(Math.Abs(style.Outline!.Value.R - At(painted, 20, 0).R), 0, 1);
            Assert.NotEqual(style.Outline!.Value, At(painted, 20, 20));
            if (style.Gradient > 0)
                Assert.True(At(painted, 20, 8).R + At(painted, 20, 8).G + At(painted, 20, 8).B
                    > At(painted, 20, 32).R + At(painted, 20, 32).G + At(painted, 20, 32).B);
            else
                Assert.Equal(At(painted, 20, 8), At(painted, 20, 32));
            // Outside the icon there is nothing, except a glow.
            Color beside = At(painted, -2, 20);
            Assert.Equal(style.Glow is null, beside.A == 0);
        }
    }

    /// <summary>
    /// Rules text is bigger on a hovered or enlarged card, and the frame leaves room for at least two lines of it at the
    /// largest size, above the lowest line the frame allows.
    /// </summary>
    [Fact]
    public void LargeCardsHaveBiggerRulesTextThatStaysOnTheFrame()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        CardFrameSettings frames = data.Load<CardFrameSettings>("Card/Frames.json");
        Assert.True(frames.LargeRules.Scale > 1);
        FrameRules rules = frames.Rules;
        // Two lines at the largest size must fit, so a longer text than today's one-line rules still has room.
        Assert.True(rules.Y + rules.LineHeight * frames.LargeRules.Scale <= frames.LargeRules.LastBaseline);
        Assert.True(frames.LargeRules.LastBaseline < frames.Height);
    }

    /// <summary>
    /// The window the board opens in, and the smallest it can be, have the board's own size, so that it starts with no
    /// black bars and has none at its smallest.
    /// </summary>
    [Fact]
    public void ThePlayWindowHasTheBoardsShape()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        GameSettings game = data.Load<GameSettings>("Game/Game.json");
        BoardSettings board = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        Assert.Equal((double)board.DesignWidth / board.DesignHeight, (double)game.WindowWidth / game.WindowHeight, 3);
        Assert.Equal((board.DesignWidth, board.DesignHeight), (game.WindowWidth, game.WindowHeight));
        Assert.Equal((board.DesignWidth, board.DesignHeight), (game.MinWindowWidth, game.MinWindowHeight));
    }

    /// <summary>The largest play window is the biggest of the board's shape that fits the desktop, so it has no bars.</summary>
    [Fact]
    public void TheLargestWindowFitsTheDesktopInTheBoardsShape()
    {
        double ratio = 1280.0 / 720;
        // An ultrawide desktop is limited by its height, a tall one by its width.
        Assert.Equal(new Microsoft.Xna.Framework.Point(2488, 1400), WindowShape.LargestFit(3440, 1400, ratio));
        Assert.Equal(new Microsoft.Xna.Framework.Point(1000, 562), WindowShape.LargestFit(1000, 1500, ratio));
        Assert.Equal(new Microsoft.Xna.Framework.Point(1280, 720), WindowShape.LargestFit(1280, 720, ratio));
        // A desktop of unknown size does not overflow.
        Microsoft.Xna.Framework.Point unknown = WindowShape.LargestFit(int.MaxValue, int.MaxValue, ratio);
        Assert.True(unknown.X > 0 && unknown.Y > 0);
    }

    /// <summary>
    /// The game asks before giving up a match and before leaving from the title screen: both questions have words
    /// and buttons in data, as do the keys that answer them.
    /// </summary>
    [Fact]
    public void TheQuestionsTheGameAsksAreInData()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        DialogSettings dialog = data.Load<DialogSettings>("Game/Dialog.json");
        Assert.All(new[] { "forfeit", "exit" }, name =>
        {
            DialogText words = dialog.Dialogs[name];
            Assert.False(string.IsNullOrWhiteSpace(words.Message));
            Assert.NotEqual(words.Confirm, words.Cancel);
        });
        Assert.Contains("forfeit", dialog.Dialogs["forfeit"].Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("exit", dialog.Dialogs["exit"].Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(dialog.Panel.Width > 2 * dialog.Button.Width + dialog.Button.Gap);

        InputSettings input = data.Load<InputSettings>("Game/Input.json");
        Assert.Contains(Microsoft.Xna.Framework.Input.Keys.Enter, input.Confirm.Keys);
        Assert.Contains(Microsoft.Xna.Framework.Input.Keys.Escape, input.Cancel.Keys);
        Assert.Contains(Microsoft.Xna.Framework.Input.Keys.Escape, input.Quit.Keys);
    }

    /// <summary>Charm and Relic are card types, but have no rules yet, so a card of either is rejected.</summary>
    [Fact]
    public void CharmAndRelicAreRegisteredButHaveNoRulesYet()
    {
        Assert.Equal(
            new[] { "Creature", "Interrupt", "Ritual", "Charm", "Relic" }, Enum.GetNames<CardType>());
        Assert.Throws<InvalidDataException>(
            () => new CardDefinition("c", "C", Cost: 1, Type: CardType.Charm, Draw: 1).Validate("c.json"));
        Assert.Throws<InvalidDataException>(
            () => new CardDefinition("r", "R", Cost: 1, Type: CardType.Relic, Draw: 1).Validate("c.json"));
    }

    /// <summary>A creature sleeps for the rest of the turn it is cast.</summary>
    [Fact]
    public void ANewCreatureSleepsUntilTheTurnEnds()
    {
        Match match = NewMatch(Rules with { NewCardsCanAttack = false });
        Assert.True(match.CanCastAt(0, 1));
        match.Cast(0, 1);
        Assert.False(match.CanCastAt(0, 1));
        Assert.True(match.IsAsleep(Side.Player, 1));

        FinishTurn(match);

        Assert.False(match.IsAsleep(Side.Player, 1));
        FinishTurn(match);
        Assert.False(match.IsAsleep(Side.Player, 1));
    }

    /// <summary>The game ends when a side has no life left.</summary>
    [Fact]
    public void ReachingZeroLifeLoses()
    {
        Match match = NewMatch(Rules with { StartingLife = 3 }, player: Strong);
        match.Cast(0, 0);

        FinishTurn(match);

        Assert.Equal(TurnPhase.Over, match.Phase);
        Assert.Equal(Side.Player, match.Winner);
        Assert.False(match.LostByEmptyDeck);
    }

    /// <summary>The game ends when a side cannot draw.</summary>
    [Fact]
    public void FailingToDrawLoses()
    {
        // Eight cards: the player's opening hand and one draw. The opponent has the same.
        Match match = NewMatch(deckSize: 8);
        FinishTurn(match); // opponent draws its last card
        Assert.Equal(TurnPhase.Play, match.Phase);

        FinishTurn(match); // the player has none left

        Assert.Equal(Side.Opponent, match.Winner);
        Assert.True(match.LostByEmptyDeck);
        Assert.False(match.Cast(0, 0));
    }

    /// <summary>Bad deck lists are errors.</summary>
    [Fact]
    public void ADeckOfTheWrongSizeOrWithAnUnknownCardIsRejected()
    {
        var set = new CardSet([Weak]);

        Assert.Throws<InvalidDataException>(() => new DeckList([new("weak", 39)]).Build(set, 40, "d.json"));
        Assert.Throws<InvalidDataException>(() => new DeckList([new("nope", 40)]).Build(set, 40, "d.json"));
        Assert.Equal(40, new DeckList([new("weak", 40)]).Build(set, 40, "d.json").Count);
    }

    /// <summary>The opponent casts and places cards in the order its behaviour gives.</summary>
    /// <param name="priority">How cards are compared.</param>
    /// <param name="first">The kind of slot preferred.</param>
    /// <param name="cost">The cost of the card expected to be chosen.</param>
    /// <param name="slot">The slot expected to be chosen.</param>
    [Theory]
    [InlineData("HighestCost", "Open", 2, 1)]
    [InlineData("LowestCost", "Destroy", 1, 0)]
    public void TheOpponentFollowsItsBehavior(string priority, string first, int cost, int slot)
    {
        // The player has a card in slot 0 that either of the opponent's cards can destroy.
        var cheap = new CardDefinition("cheap", "Cheap", Cost: 1, Attack: 1, Defense: 1);
        var better = new CardDefinition("better", "Better", Cost: 2, Attack: 2, Defense: 2);
        CardDefinition[] mixed = [.. Enumerable.Range(0, 40).Select(i => i % 2 == 0 ? cheap : better)];
        var match = new Match(Rules with { ManaWellStart = 2 }, Enumerable.Repeat(Weak, 40), mixed, new Random(1));
        match.Cast(0, 0);
        FinishTurn(match);
        SlotChoice preferred = Enum.Parse<SlotChoice>(first);
        var behavior = new OpponentBehavior([Enum.Parse<CardPreference>(priority)],
            [preferred, .. Enum.GetValues<SlotChoice>().Where(choice => choice != preferred)],
            [DamageTarget.Destroy, DamageTarget.Survive], BoardEnd.Leftmost);

        var chosen = SimpleOpponent.ChooseCast(match, behavior);

        Assert.NotNull(chosen);
        Assert.Equal(cost, match[Side.Opponent].Hand[chosen.Value.HandIndex].Cost);
        Assert.Equal(slot, chosen.Value.Slot);
    }

    /// <summary>A behaviour that leaves out a kind of slot is an error.</summary>
    [Fact]
    public void ABehaviorMustRankEverySlotKind() => Assert.Throws<InvalidDataException>(
        () => new OpponentBehavior([], [SlotChoice.Open, SlotChoice.Open, SlotChoice.Destroy],
            [DamageTarget.Destroy, DamageTarget.Survive], BoardEnd.Leftmost).Validate("m.json"));

    /// <summary>The AppData files load and always produce a winner.</summary>
    [Fact]
    public void TheShippedDataPlaysComputerAgainstComputerToTheEnd()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        GameRules rules = data.Load<GameRules>("Rules/Rules.json");
        MatchSettings setup = data.Load<MatchSettings>("Match.json");
        Assert.Equal("Shagobeth", data.Load<CharacterData>(setup.Player.Character).Name);
        Assert.Equal(["Zombies", "Rats", "Bats"],
            setup.Opponents.Select(side => data.Load<CharacterData>(side.Character).Name));

        // Sir Roderick is in no match, but his deck must load and play.
        SideSettings roderick = setup.Player with { Character = "Actor/SirRoderick/SirRoderick.json" };
        Assert.Equal(40, data.LoadDeck(roderick, rules).Count);
        for (int seed = 0; seed < 20; seed++)
        {
            var spar = new Match(rules, data.LoadDeck(roderick, rules), data.LoadDeck(setup.Player, rules),
                new Random(seed));
            var plain = new OpponentBehavior([CardPreference.HighestCost],
                [SlotChoice.Destroy, SlotChoice.Open, SlotChoice.Other],
                [DamageTarget.Destroy, DamageTarget.Survive], BoardEnd.Leftmost);
            for (int turns = 0; spar.Phase != TurnPhase.Over; turns++)
            {
                Assert.True(turns < 200, "The match did not end.");
                // A limit, so that a cast that never runs out cannot hang the test.
                for (int casts = 0; casts < 20 && SimpleOpponent.ChooseCast(spar, plain) is var (card, slot); casts++)
                    Assert.True(spar.Cast(card, slot));
                FinishTurn(spar);
            }
        }

        foreach (SideSettings opponent in setup.Opponents)
        {
            OpponentBehavior behavior = data.LoadBehavior(opponent);
            for (int seed = 0; seed < 50; seed++)
            {
                var match = new Match(rules, data.LoadDeck(setup.Player, rules),
                    data.LoadDeck(opponent, rules), new Random(seed));
                for (int turns = 0; match.Phase != TurnPhase.Over; turns++)
                {
                    Assert.True(turns < 200, "The match did not end.");
                    while (SimpleOpponent.ChooseCast(match, behavior) is var (card, slot))
                        Assert.True(match.Cast(card, slot));
                    FinishTurn(match);
                }

                Assert.NotNull(match.Winner);
            }
        }
    }

    /// <summary>The rules decide whose creatures each kind of spell goes at.</summary>
    [Fact]
    public void TheRulesSayWhereSpellsGo()
    {
        var bolt = new CardDefinition("bolt", "Bolt", Cost: 0, Type: CardType.Ritual, Damage: 1);

        Assert.Equal(Side.Opponent, NewMatch(player: bolt).TargetSide(0));
        Assert.Equal(Side.Player,
            NewMatch(Rules with { DamageSpellsTarget = SpellTarget.Own }, player: bolt).TargetSide(0));
    }

    /// <summary>Damage beyond what a blocker can take reaches its side only if the rules say so.</summary>
    [Theory]
    [InlineData(false, 20)]
    [InlineData(true, 18)]
    public void ExcessDamageFollowsTheRules(bool carries, int life)
    {
        Match match = NewMatch(Rules with { ExcessDamageHitsPlayer = carries, NewCardsCanAttack = false },
            player: Strong);
        FinishTurn(match);
        Assert.True(match.Cast(0, 0));
        FinishTurn(match);
        Assert.True(match.Cast(0, 0));
        FinishTurn(match);
        FinishTurn(match);

        // On the player's next turn the strong card attacks the weak one, with 2 damage to spare.
        FinishTurn(match);

        Assert.Equal(life, match[Side.Opponent].Life);
    }

    /// <summary>Running out of cards loses only if the rules say so.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnEmptyDeckFollowsTheRules(bool loses)
    {
        Match match = NewMatch(Rules with { EmptyDeckLoses = loses }, deckSize: 7);

        Assert.Equal(loses, match.LostByEmptyDeck);
    }

    /// <summary>Data can have a lost battle replayed and a final win stay on the last opponent.</summary>
    [Fact]
    public void TheCampaignFollowsItsRules()
    {
        var campaign = new Campaign(2, new(CampaignStep.Next, CampaignStep.Repeat, CampaignStep.Repeat));

        campaign.Finish(Side.Player);
        campaign.Finish(Side.Opponent);
        Assert.Equal(1, campaign.Opponent);
        Assert.False(campaign.HasNextBattle(Side.Player));
        campaign.Finish(Side.Player);
        Assert.Equal(1, campaign.Opponent);
    }

    /// <summary>Orders that could not be followed are refused, naming the file.</summary>
    [Fact]
    public void ImpossibleOrdersAreRefused()
    {
        Assert.Contains("Match.json", Assert.Throws<InvalidDataException>(() =>
            new CampaignRules(CampaignStep.Next, CampaignStep.Next, CampaignStep.Restart).Validate("Match.json"))
            .Message);
        Assert.Contains("Game/Flow.json", Assert.Throws<InvalidDataException>(() =>
            new FlowSettings([SceneId.Board, SceneId.Title]).Validate("Game/Flow.json")).Message);
    }

    /// <summary>Spent mana shows again as the turn ends, or only when its side's next turn starts.</summary>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void ManaRefillsWhenTheRulesSay(bool atTurnEnd, int mana)
    {
        Match match = NewMatch(Rules with
        {
            CastingSpendsMana = true,
            ManaRefills = atTurnEnd ? ManaRefill.TurnEnd : ManaRefill.TurnStart,
        });
        Assert.True(match.Cast(0, 0));

        FinishTurn(match);

        Assert.Equal(mana, match[Side.Player].Mana);
    }

    /// <summary>A defense bonus ends at its side's next turn unless the rules make it permanent.</summary>
    [Theory]
    [InlineData(true, 4)]
    [InlineData(false, 1)]
    public void ADefenseBonusLastsAsTheRulesSay(bool permanent, int defense)
    {
        var shield = new CardDefinition("shield", "Shield", Cost: 0, Type: CardType.Ritual, DefenseBonus: 3);
        var match = new Match(
            Rules with { DefenseBonusLasts = permanent ? BonusDuration.Permanent : BonusDuration.UntilNextTurn },
            Enumerable.Repeat(Weak, 20).Concat(Enumerable.Repeat(shield, 20)),
            Enumerable.Repeat(Weak, 40), new Random(1));
        int creature = Enumerable.Range(0, match[Side.Player].Hand.Count)
            .First(i => match[Side.Player].Hand[i] == Weak);
        Assert.True(match.Cast(creature, 0));
        int spell = Enumerable.Range(0, match[Side.Player].Hand.Count)
            .First(i => match[Side.Player].Hand[i] == shield);
        Assert.True(match.Cast(spell, 0));

        FinishTurn(match);
        FinishTurn(match);

        Assert.Equal(defense, match[Side.Player].DefenseAt(0));
    }

    /// <summary>A side over the hand size discards in the End phase, and only then does the turn pass.</summary>
    [Fact]
    public void ASideOverTheHandSizeDiscardsBeforeTheTurnPasses()
    {
        Match match = NewMatch(Rules with { MaxHandSize = 7 });
        Assert.Equal(8, match[Side.Player].Hand.Count);

        FinishTurn(match, discard: false);

        Assert.Equal(TurnPhase.End, match.Phase);
        Assert.Equal(Side.Player, match.Current);
        Assert.Equal(1, match.MustDiscard);
        Assert.False(match.Discard(8));
        Assert.True(match.Discard(0));
        Assert.Equal(7, match[Side.Player].Hand.Count);
        Assert.Single(match[Side.Player].Discard);
        Assert.Equal(Side.Opponent, match.Current);
        Assert.Equal(TurnPhase.Play, match.Phase);
        Assert.Equal(0, match.MustDiscard);
    }

    /// <summary>Sorting the hand puts the cards in order and keeps ties in their places.</summary>
    [Fact]
    public void SortingTheHandOrdersItAndKeepsTies()
    {
        CardDefinition[] deck = [Weak with { Name = "B", Cost = 1 }, Weak with { Name = "A", Cost = 3 },
            Weak with { Name = "C", Cost = 1 }];
        PlayerState side = new(Rules, deck);
        side.Draw();
        side.Draw();
        side.Draw();

        side.SortHand((a, b) => a.Cost.CompareTo(b.Cost));

        Assert.Equal(["C", "B", "A"], side.Hand.Select(card => card.Name));
        // The deck's last card is drawn first, so C came before B and the cost tie keeps that order.
        side.SortHand((a, b) => string.Compare(a.Name, b.Name, StringComparison.Ordinal));
        Assert.Equal(["A", "B", "C"], side.Hand.Select(card => card.Name));
    }

    /// <summary>A hand within the size lets the turn pass at once.</summary>
    [Fact]
    public void AHandWithinTheHandSizePassesTheTurnAtOnce()
    {
        Match match = NewMatch(Rules with { MaxHandSize = 8 });

        FinishTurn(match);

        Assert.Equal(Side.Opponent, match.Current);
        Assert.Equal(TurnPhase.Play, match.Phase);
    }

    /// <summary>The computer discards the card it would least like to cast.</summary>
    [Fact]
    public void TheComputerDiscardsItsLeastWantedCard()
    {
        Match match = NewMatch(Rules with { MaxHandSize = 7 }, player: Weak);
        OpponentBehavior behavior = new(
            [CardPreference.HighestCost], [SlotChoice.Destroy, SlotChoice.Open, SlotChoice.Other],
            [DamageTarget.Destroy, DamageTarget.Survive], BoardEnd.Leftmost);

        // With equal cards the first is the one given up; the pick is a valid hand position.
        int pick = SimpleOpponent.ChooseDiscard(match, behavior);

        Assert.InRange(pick, 0, match[Side.Player].Hand.Count - 1);
    }
}
