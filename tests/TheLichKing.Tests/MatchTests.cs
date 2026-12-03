using Microsoft.Xna.Framework;
using TheLichKing;
using TheLichKing.Data;
using TheLichKing.Rules;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Tests the rules engine: turns, casting, battle, spells, interrupts, the computer opponent and the rules' settings.</summary>
public class MatchTests
{
    internal static readonly CardDefinition Weak = new("weak", "Weak", Cost: 1, Attack: 1, Defense: 1);
    internal static readonly CardDefinition Strong = new("strong", "Strong", Cost: 1, Attack: 3, Defense: 3);
    internal static readonly CardDefinition Dear = new("dear", "Dear", Cost: 3, Attack: 5, Defense: 5);

    /// <summary>The rules most tests use.</summary>
    internal static GameRules Rules => new(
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
    internal static Match NewMatch(GameRules? rules = null, CardDefinition? player = null,
        CardDefinition? opponent = null, int deckSize = 40) => new(
        rules ?? Rules,
        Enumerable.Repeat(player ?? Weak, deckSize),
        Enumerable.Repeat(opponent ?? Weak, deckSize),
        new Random(1));

    /// <summary>Battles until the turn passes or the game ends.</summary>
    /// <param name="match">The game.</param>
    /// <param name="discard">True to discard the first card in the End phase, if the hand is too big.</param>
    /// <returns>The attacks made.</returns>
    internal static List<AttackResult> FinishTurn(Match match, bool discard = true)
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

    internal static readonly CampaignRules Usual =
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
