using System.IO.Compression;
using ShovelchickGames.Startup;
using TheLichKing.Data;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Checks that the shipped AppData files load.</summary>
public class GameDataTests
{
    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "AppData");

    /// <summary>Every settings file loads, and the images and sounds they name are there.</summary>
    [Fact]
    public void ShippedFilesLoadAndTheirAssetsExist()
    {
        using var data = new GameData(Root);

        data.Load<GameSettings>("Game/Game.json");
        data.Load<InputSettings>("Game/Input.json");
        data.Load<FlowSettings>("Game/Flow.json").Validate("Game/Flow.json");
        StudioIntroSettings intro = data.Load<StudioIntroSettings>("Game/SGIntro/SGIntro.json");
        DungineSettings dungine = data.Load<DungineSettings>("Dungine/Dungine.json");
        TitleSettings title = data.Load<TitleSettings>("Game/TitleScreen/TitleScreen.json");
        BoardSettings board = data.Load<BoardSettings>("GameBoard/GameBoard.json");
        FontFile font = data.Load<FontFile>(board.Font);
        FontFile cardFont = data.Load<FontFile>(board.CardFont);
        FontFile manaFont = data.Load<FontFile>(board.ManaFont);
        MatchSettings match = data.Load<MatchSettings>("Match.json");

        string[] assets =
        [
            intro.Ident.WordmarkImage,
            dungine.Frames,
            dungine.Sound,
            title.TopWordImage,
            title.MainWordImage,
            Assert.IsType<string>(title.AppearanceSound),
            title.PlayButton.Image,
            match.Player.Portrait,
            .. match.Opponents.Select(opponent => opponent.Portrait),
            font.File,
            cardFont.File,
            manaFont.File,
            .. board.Style.Sleep.Pieces.Select(piece => piece.Image),
        ];
        Assert.All(assets, asset => Assert.True(File.Exists(Path.Combine(Root, asset)), asset));

        using ZipArchive frames = ZipFile.OpenRead(Path.Combine(Root, dungine.Frames));
        Assert.Equal(8.5, frames.Entries.Count / dungine.FramesPerSecond);
        Assert.Equal(Enumerable.Range(0, frames.Entries.Count).Select(i => $"frame-{i:D4}.png"),
            frames.Entries.Select(frame => frame.Name).Order(StringComparer.Ordinal));
    }
}
