using TheLichKing.Data;
using Xunit;

namespace TheLichKing.Tests;

/// <summary>Checks that a bad data file is reported so that it can be found and fixed.</summary>
public class LoadErrorTests
{
    /// <summary>Badly written JSON is reported with the file and a line counted from one.</summary>
    [Fact]
    public void ABadFileIsNamedWithItsLine()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            File.WriteAllText(Path.Combine(root, "Game.json"), "{\n  \"windowTitle\": \"x\",\n  oops\n}");
            using var data = new GameData(root);

            var error = Assert.Throws<InvalidDataException>(() => data.Load<GameSettings>("Game.json"));

            Assert.Contains("Game.json, line 3 is not valid.", error.Message);
            Assert.DoesNotContain("LineNumber", error.Message);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}