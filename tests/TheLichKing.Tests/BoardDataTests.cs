// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheLichKing;
using TheLichKing.Data;
using TheLichKing.Rules;
using Xunit;
using static TheLichKing.Tests.MatchTests;

namespace TheLichKing.Tests;

/// <summary>Tests the board's text, window shape and questions, which come from data.</summary>
public class BoardDataTests
{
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
        // Every question a screen asks is written, and the board's gives the match up while the title's leaves the game.
        FlowSettings flow = data.Load<FlowSettings>("Game/Flow.json");
        Assert.All(flow.Questions!.Values, name => Assert.True(dialog.Dialogs.ContainsKey(name), name));
        Assert.Equal(DialogAction.ReturnToTitle, dialog.Dialogs[flow.Questions[SceneId.Board]].OnConfirm);
        Assert.Equal(DialogAction.ExitGame, dialog.Dialogs[flow.Questions[SceneId.Title]].OnConfirm);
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
}
