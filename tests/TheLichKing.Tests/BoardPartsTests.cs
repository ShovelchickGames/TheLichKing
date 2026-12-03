// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheLichKing.Data;
using TheLichKing.Rules;
using TheLichKing.Scenes;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Tests the parts of the board that need no graphics device: text layout, geometry, life changes and sleep fades.</summary>
public class BoardPartsTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    private static BoardSettings Board()
    {
        using var data = new GameData(AppData);
        return data.Load<BoardSettings>("GameBoard/GameBoard.json");
    }

    /// <summary>Every character is as wide as the text size, so widths are easy to count.</summary>
    private static CardText Text(BoardText? words = null) => new((text, size) => text.Length * size, words ?? Board().Text);

    private static FrameRules Rules(float maxWidth = 100) =>
        new(X: 0, Y: 10, Size: 10, LineHeight: 10, MaxWidth: maxWidth, CutoutX: 80, CutoutTop: 1000, CutoutGap: 0);

    /// <summary>A name's first line takes whole words up to the limit; a long first word still goes alone.</summary>
    [Fact]
    public void ANameIsSplitAtWholeWordsWithinTheLimit()
    {
        Assert.Equal(["Ash"], CardText.SplitName("Ash", 10));
        Assert.Equal(["Ash Wolf", "Of The Pit"], CardText.SplitName("Ash Wolf Of The Pit", 10));
        Assert.Equal(["Extraordinarily", "Long"], CardText.SplitName("Extraordinarily Long", 5));
        Assert.Equal([""], CardText.SplitName("", 5));
    }

    /// <summary>Rules text breaks at spaces, and a line that would reach the notch ends before it.</summary>
    [Fact]
    public void RulesTextWrapsAndStaysOutOfTheNotch()
    {
        CardText text = Text();
        Assert.Equal(["aaaa bbbb", "cccc"], text.WrapRules("aaaa bbbb cccc", Rules(maxWidth: 90) with { Size = 10 }));

        // The second line dips into the notch (from 15 down), so it has only up to CutoutX less the gap.
        FrameRules notched = Rules(maxWidth: 100) with { CutoutTop = 15, CutoutX = 50 };
        Assert.Equal(["aaaaaaaa", "bbbbb", "cc"], text.WrapRules("aaaaaaaa bbbbb cc", notched));
    }

    /// <summary>Text too long for its room is cut short with an ellipsis, and short text is left alone.</summary>
    [Fact]
    public void LongTextIsCutShortWithAnEllipsis()
    {
        CardText text = Text();
        Assert.Equal("Short", text.Ellipsize("Short", 1, 10));
        Assert.Equal("Very...", text.Ellipsize("Very long name", 1, 7));
        Assert.Equal(["a", "b..."], text.LimitRules(["a", "b", "c"], Rules() with { Size = 1 }, 2));
    }

    /// <summary>Large rules text falls back to the usual size when it would reach below the lowest line allowed.</summary>
    [Fact]
    public void LargeRulesTextShrinksToFit()
    {
        CardText text = Text();
        FrameRules rules = Rules(maxWidth: 40) with { Size = 10, LineHeight = 10, Y = 10 };
        string words = string.Join(' ', Enumerable.Repeat("word", 6));

        (FrameRules fits, _) = text.FitLargeRules(words, rules, new FrameLargeRules(Scale: 1.3f, LastBaseline: 1000));
        Assert.True(fits.Size > rules.Size);

        (FrameRules tight, List<string> lines) = text.FitLargeRules(words, rules, new FrameLargeRules(1.3f, 60));
        Assert.Equal(rules, tight);
        Assert.Equal(text.WrapRules(words, rules), lines);
    }

    /// <summary>Type lines and rules summaries come from the board's words.</summary>
    [Fact]
    public void CardsAreDescribedInTheBoardsWords()
    {
        BoardText words = Board().Text;
        CardText text = Text(words);
        Assert.Equal(words.FrameInterrupt, text.KindText(new CardDefinition("a", "A", 1, Type: CardType.Interrupt, Heal: 1)));
        Assert.Equal($"{words.FrameCreature} - RAT",
            text.KindText(new CardDefinition("b", "B", 1, Attack: 1, Defense: 1, Subtype: "Rat")));
        Assert.Contains("3", text.SpellSummary(new CardDefinition("c", "C", 1, Type: CardType.Ritual, Damage: 3)));
    }

    /// <summary>The board fits the window without stretching and is centred; a point converts back to design pixels.</summary>
    [Fact]
    public void TheBoardFitsTheWindowCentred()
    {
        (float scale, Vector2 offset) = BoardGeometry.Fit(2000, 1000, 1000, 500);
        Assert.Equal(2f, scale);
        Assert.Equal(Vector2.Zero, offset);

        (scale, offset) = BoardGeometry.Fit(1000, 1000, 1000, 500);
        Assert.Equal(1f, scale);
        Assert.Equal(new Vector2(0, 250), offset);
        Assert.Equal(new Point(500, 250), BoardGeometry.ToDesign(new Point(500, 500), scale, offset));
    }

    /// <summary>The hand is fanned about its middle, and spread no wider than the row of slots.</summary>
    [Fact]
    public void TheHandFansAndNeverOutgrowsTheSlots()
    {
        BoardLayout layout = Board().Layout;
        int row = BoardGeometry.SlotsRowWidth(layout, 5);
        int width = BoardGeometry.HandCardWidth(layout, row);

        Assert.Equal(0f, BoardGeometry.Fan(layout, 2, 5).Angle, 5);
        Assert.Equal(-BoardGeometry.Fan(layout, 4, 5).Angle, BoardGeometry.Fan(layout, 0, 5).Angle, 5);
        Assert.True(BoardGeometry.Fan(layout, 0, 5).Drop > BoardGeometry.Fan(layout, 2, 5).Drop);

        float spread = BoardGeometry.HandStep(layout, width, visibleWidth: width, count: 12, row);
        Assert.True(width + spread * 11 <= row + 0.001f);
        Assert.True(BoardGeometry.HandStep(layout, width, visibleWidth: 1, count: 3, row)
            >= (width + layout.HandGap) * layout.HandMinSpreadFraction - 0.001f);

        float middle = 500;
        int first = BoardGeometry.RowLeft(middle, width, spread, 0, 12);
        int last = BoardGeometry.RowLeft(middle, width, spread, 11, 12);
        Assert.InRange((first + last + width) / 2f - middle, -1, 1);
    }

    /// <summary>A change in life shows its amount, fades, flashes once per point, and then goes.</summary>
    [Fact]
    public void ALifeChangeShowsFlashesAndGoes()
    {
        var style = new LifeChangeStyle(FadeInSeconds: 1, HoldSeconds: 1, FadeOutSeconds: 1, TextSize: 10, Gap: 1,
            LossColor: Color.Red, GainColor: Color.Green, FlashSeconds: 0.2f, MinFlashSeconds: 0.05f, MaxFlashSeconds: 1);
        var tracker = new LifeChangeTracker(style);
        int[] life = [20, 20];
        tracker.Reset(side => life[(int)side]);
        Assert.Null(tracker.Now(Side.Player, 0));

        life[(int)Side.Player] = 17;
        tracker.Note(side => life[(int)side], clock: 10);

        (int change, bool flashing, float opacity) = tracker.Now(Side.Player, 10.05f)!.Value;
        Assert.Equal(-3, change);
        Assert.True(flashing);
        Assert.InRange(opacity, 0.04f, 0.06f);
        Assert.Equal(1f, tracker.Now(Side.Player, 11.5f)!.Value.Opacity);
        // Three points make three flashes, and the band is dark after them.
        Assert.False(tracker.Now(Side.Player, 10.9f)!.Value.Flashing);
        Assert.Null(tracker.Now(Side.Opponent, 10.5f));
        Assert.Null(tracker.Now(Side.Player, 13.1f));
        Assert.Null(tracker.Now(Side.Player, 10.1f));
    }

    /// <summary>A new creature's icon fades in while it sleeps, and goes at once if the creature does.</summary>
    [Fact]
    public void ASleepingCreatureHasAnIconThatFadesIn()
    {
        SleepStyle style = Board().Style.Sleep with { FadeInSeconds = 1, FadeOutSeconds = 1 };
        var strong = new CardDefinition("s", "S", 1, Attack: 1, Defense: 9);
        var rules = new GameRules(20, 5, 7, 99, 40, 40, 5, 1, 1, false, FirstSide.Player, true, NewCardsCanAttack: false,
            false, SpellTarget.Enemy, SpellTarget.Own, false, ManaRefill.TurnEnd, BonusDuration.UntilNextTurn, true);
        var match = new Match(rules, Enumerable.Repeat(strong, 40), Enumerable.Repeat(strong, 40), new Random(1));
        var fades = new SleepFades(style);

        fades.Advance(match, 0.5f);
        Assert.Empty(fades.Showing);

        Assert.True(match.Cast(0, 2));
        fades.Advance(match, 0.5f);
        var shown = Assert.Single(fades.Showing);
        Assert.Equal((Side.Player, 2), (shown.Side, shown.Slot));
        Assert.Equal(0.5f, shown.Level, 3);

        // Once the turn has passed it fades out again.
        match.BeginBattle();
        while (match.Current == Side.Player)
            match.StepBattle();
        fades.Advance(match, 1f);
        Assert.Empty(fades.Showing);
    }
}
