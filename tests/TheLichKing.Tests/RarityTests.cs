// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheLichKing;
using TheLichKing.Data;
using TheLichKing.Rules;
using Xunit;
using static TheLichKing.Tests.MatchTests;
using static TheLichKing.Tests.SetDataTests;

namespace TheLichKing.Tests;

/// <summary>Tests the rarities and how they colour a set icon.</summary>
public class RarityTests
{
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
}
