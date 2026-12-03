// 261203_code
// 261203_documentation

using TheLichKing.Data;
using TheLichKing.Rules;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Tests the checks on settings, the hand sort, and the rule edges found in review.</summary>
public class ReviewFixTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    private static readonly GameRules Rules = new(
        StartingLife: 20, BoardSlots: 5, OpeningHandSize: 7, MaxHandSize: 99, DeckSize: 40, MaxCopies: 40, ManaWellStart: 1,
        ManaWellIncrease: 1, CardsDrawnPerTurn: 1, CastingSpendsMana: false, FirstSide: FirstSide.Player,
        FirstSideDrawsOnFirstTurn: true, NewCardsCanAttack: true, DamageCarriesOver: false,
        DamageSpellsTarget: SpellTarget.Enemy, BonusSpellsTarget: SpellTarget.Own, ExcessDamageHitsPlayer: false,
        ManaRefills: ManaRefill.TurnEnd, DefenseBonusLasts: BonusDuration.UntilNextTurn, EmptyDeckLoses: true);

    /// <summary>The settings the game ships with pass the checks added to them, and the new frame data is complete.</summary>
    [Fact]
    public void TheShippedSettingsPassTheirChecks()
    {
        using var data = new GameData(AppData);
        data.Load<GameSettings>("Game/Game.json").Validate("Game/Game.json");
        data.Load<DialogSettings>("Game/Dialog.json").Validate("Game/Dialog.json");
        data.Load<BoardSettings>("GameBoard/GameBoard.json").Validate("GameBoard/GameBoard.json");

        CardFrameSettings frames = data.Load<CardFrameSettings>("Card/Frames.json");
        Assert.All(frames.Frames.Keys, color => Assert.True(frames.GlowColors.ContainsKey(color), color));
        Assert.True(frames.Notch.Right > frames.Notch.Left && frames.Notch.Bottom > frames.Notch.Top);
    }

    /// <summary>Values the game would divide by, or look up, are refused with the file named.</summary>
    [Fact]
    public void SettingsThatWouldBreakTheGameAreRefused()
    {
        using var data = new GameData(AppData);
        GameSettings game = data.Load<GameSettings>("Game/Game.json");
        Assert.Contains("Game.json", Assert.Throws<InvalidDataException>(
            () => (game with { WindowHeight = 0 }).Validate("Game.json")).Message);

        FlowSettings flow = data.Load<FlowSettings>("Game/Flow.json");
        Assert.Contains("Game/Flow.json", Assert.Throws<InvalidDataException>(() =>
            (flow with { Scenes = [SceneId.Title, SceneId.Board], Questions = new() { [SceneId.DungineIntro] = "exit" } }).Validate("Game/Flow.json")).Message);

        BoardSettings board = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        BoardSettings Sorted(string[] order) => board with
        {
            Layout = board.Layout with { HandSortButton = board.Layout.HandSortButton with { Order = order } }
        };
        Assert.Throws<InvalidDataException>(() => Sorted([]).Validate("GameBoard.json"));
        Assert.Contains("Colour", Assert.Throws<InvalidDataException>(
            () => Sorted(["Name", "Colour"]).Validate("GameBoard.json")).Message);
        Assert.Contains("\"Color\"", Assert.Throws<InvalidDataException>(() => (board with
        {
            Text = board.Text with { SortLabels = board.Text.SortLabels.Where(pair => pair.Key != "Color").ToDictionary() }
        }).Validate("GameBoard.json")).Message);
        Assert.Throws<InvalidDataException>(() => (board with
        {
            Style = board.Style with { Sleep = board.Style.Sleep with { CycleSeconds = 0 } }
        }).Validate("GameBoard.json"));

        SpellEffect effect = data.Load<SpellEffect>("Effects/Fireball/Fireball.json");
        Assert.Throws<InvalidDataException>(() => (effect with { FlightSeconds = 0 }).Validate("Fireball.json"));
    }

    /// <summary>An interrupt costs what its card says even when casting does not spend mana.</summary>
    [Fact]
    public void AnInterruptCostingMoreThanTheWellCannotBeCastWhenCastingSpendsNothing()
    {
        var weak = new CardDefinition("weak", "Weak", 1, Attack: 1, Defense: 1);
        var dear = new CardDefinition("dear", "Dear", 5, Type: CardType.Interrupt, Heal: 2);
        var cheap = dear with { Id = "cheap", Name = "Cheap", Cost = 1 };
        var match = new Match(Rules, [weak, weak, weak, weak, weak, weak, dear, cheap], [weak, weak, weak], new Random(1));
        PlayerState player = match[Side.Player];

        int dearAt = player.Hand.ToList().IndexOf(dear);
        int cheapAt = player.Hand.ToList().IndexOf(cheap);
        Assert.True(dearAt >= 0 && cheapAt >= 0);
        Assert.False(match.CanCastInterrupt(Side.Player, dearAt));
        Assert.True(match.CanCastInterrupt(Side.Player, cheapAt));
    }

    /// <summary>The computer cannot cast interrupts, so it gives them up first.</summary>
    [Fact]
    public void TheComputerDiscardsAnInterruptItCannotCastBeforeAnythingElse()
    {
        var weak = new CardDefinition("weak", "Weak", 1, Attack: 1, Defense: 1);
        var interrupt = new CardDefinition("zap", "Zap", 9, Type: CardType.Interrupt, Damage: 1);
        var match = new Match(Rules, [weak, weak, weak, weak, weak, weak, interrupt, weak], [weak], new Random(1));
        OpponentBehavior behavior = new(
            [CardPreference.HighestCost], [SlotChoice.Destroy, SlotChoice.Open, SlotChoice.Other],
            [DamageTarget.Destroy, DamageTarget.Survive], BoardEnd.Leftmost);

        int pick = SimpleOpponent.ChooseDiscard(match, behavior);

        Assert.Equal(interrupt, match[Side.Player].Hand[pick]);
    }

    /// <summary>The hand sort puts the leading key first, then Name, then the rest, and refuses a key it does not know.</summary>
    [Fact]
    public void TheHandSortUsesTheLeadingKeyThenNameThenTheRest()
    {
        string[] keys = ["Name", "Color", "Cost", "Rarity"];
        Assert.Equal(["Cost", "Name", "Rarity", "Color"], HandSort.Priority(keys, 2));
        Assert.Equal(["Name", "Color", "Cost", "Rarity"], HandSort.Priority(keys, 0));

        string[] rarities = ["Common", "Rare"];
        var common = new CardDefinition("a", "A", 2, Rarity: "Common");
        var rare = new CardDefinition("b", "B", 2, Rarity: "Rare");
        var none = new CardDefinition("c", "C", 2);
        CardDefinition[] hand = [rare, none, common];

        Assert.Equal([none, common, rare], hand.Order(Comparer<CardDefinition>.Create(
            HandSort.Order(["Rarity"], descending: false, rarities))));
        Assert.Equal([rare, common, none], hand.Order(Comparer<CardDefinition>.Create(
            HandSort.Order(["Rarity"], descending: true, rarities))));
        Assert.Throws<ArgumentOutOfRangeException>(() => HandSort.Compare("Colour", rare, none, rarities));
        Assert.All(HandSort.Keys, key => HandSort.Compare(key, rare, none, rarities));
    }

    /// <summary>A version given when unpacking is written in the folder, for an error message to compare.</summary>
    [Fact]
    public void TheUnpackedFolderIsStampedWithTheGamesVersion()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string source = Path.Combine(root, "source");
            Directory.CreateDirectory(source);
            File.WriteAllText(Path.Combine(source, "Game.json"), "{}");
            string pack = Path.Combine(root, "AppData.pak");
            System.IO.Compression.ZipFile.CreateFromDirectory(source, pack);
            string destination = Path.Combine(root, "AppData");

            AppDataFolder.Unpack(pack, destination, "1.2.3.4");

            Assert.Equal("1.2.3.4", File.ReadAllText(Path.Combine(destination, "AppData.version")));
            Assert.Equal("", AppDataFolder.VersionNote());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>
    /// An interrupt aimed at a creature does nothing if that creature is gone, even when another copy of the same card
    /// has since been cast into its slot.
    /// </summary>
    [Fact]
    public void AnInterruptDoesNotHitALaterCopyOfItsTarget()
    {
        var strong = new CardDefinition("strong", "Strong", 1, Attack: 3, Defense: 3);
        var shield = new CardDefinition("shield", "Shield", 1, Type: CardType.Interrupt, DefenseBonus: 2);
        var match = new Match(Rules, Enumerable.Repeat(strong, 40), Enumerable.Repeat(strong, 40), new Random(1));
        PlayerState player = match[Side.Player];
        var hand = (List<CardDefinition>)typeof(PlayerState)
            .GetField("_hand", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(player)!;
        hand.Add(shield);

        Assert.True(match.Cast(0, 0));
        Assert.True(match.CastInterrupt(Side.Player, hand.IndexOf(shield), 0));
        // The creature leaves and a copy of the same card, the very same object, takes its slot.
        player.DiscardFromSlot(0);
        Assert.True(match.Cast(0, 0));
        Assert.Same(strong, player.CardAt(0));

        SpellResult result = match.ResolveStack()!;

        Assert.True(result.Fizzled);
        Assert.Equal(0, player.Bonus[0]);
    }
}

