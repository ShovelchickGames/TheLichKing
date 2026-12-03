// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheLichKing;
using TheLichKing.Data;
using TheLichKing.Rules;
using Xunit;
using static TheLichKing.Tests.MatchTests;

namespace TheLichKing.Tests;

/// <summary>Tests that cards and decks that break the rules are refused.</summary>
public class CardValidationTests
{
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

    /// <summary>A card must have the numbers its type uses.</summary>
    [Fact]
    public void ACardMissingItsNumbersIsRejected()
    {
        Assert.Throws<InvalidDataException>(() => new CardDefinition("c", "C", Cost: 1).Validate("c.json"));
        Assert.Throws<InvalidDataException>(
            () => new CardDefinition("s", "S", Cost: 1, Type: CardType.Ritual).Validate("c.json"));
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

    /// <summary>Bad deck lists are errors.</summary>
    [Fact]
    public void ADeckOfTheWrongSizeOrWithAnUnknownCardIsRejected()
    {
        var set = new CardSet([Weak]);

        Assert.Throws<InvalidDataException>(() => new DeckList([new("weak", 39)]).Build(set, 40, "d.json"));
        Assert.Throws<InvalidDataException>(() => new DeckList([new("nope", 40)]).Build(set, 40, "d.json"));
        Assert.Equal(40, new DeckList([new("weak", 40)]).Build(set, 40, "d.json").Count);
    }
}
