// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheLichKing;
using TheLichKing.Data;
using TheLichKing.Rules;
using Xunit;
using static TheLichKing.Tests.MatchTests;

namespace TheLichKing.Tests;

/// <summary>Tests how sets, mobs and decks are read from the shipped data and from files made for the test.</summary>
public class SetDataTests
{
    /// <summary>
    /// Writes a set file in its own folder, <c>Set/Name/Name.json</c>, and, if the AppData folder round it has none, the
    /// <c>Card/Library.json</c> that says where cards are kept.
    /// </summary>
    /// <param name="sets">The Set folder, in an AppData folder.</param>
    /// <param name="name">The set's folder and file name.</param>
    /// <param name="json">The set file's text.</param>
    internal static void WriteSetFile(string sets, string name, string json)
    {
        Directory.CreateDirectory(Path.Combine(sets, name));
        File.WriteAllText(Path.Combine(sets, name, name + ".json"), json);
        string library = Path.Combine(Path.GetDirectoryName(sets)!, "Card", "Library.json");
        if (!File.Exists(library))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(library)!);
            File.WriteAllText(library, """{ "setFolder": "Set", "ownerFolders": [ "Mob" ], "artExtension": ".png" }""");
        }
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

    /// <summary>The folders cards are read from, and the type of their art, come from Card/Library.json.</summary>
    [Fact]
    public void WhereCardsAreKeptComesFromTheLibraryFile()
    {
        string root = Directory.CreateTempSubdirectory().FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "Card"));
            File.WriteAllText(Path.Combine(root, "Card", "Library.json"),
                """{ "setFolder": "Decks", "ownerFolders": [ "Beasts" ], "artExtension": ".jpg" }""");
            WriteSetFile(Path.Combine(root, "Decks"), "One",
                """{ "name": "S", "code": "AAAA", "cards": [ { "id": "AAAA-Alpha", "name": "Alpha", "cost": 1, "defense": 1 } ] }""");
            File.WriteAllBytes(Path.Combine(root, "Decks", "One", "AAAA-Alpha.jpg"), [0]);
            File.WriteAllBytes(Path.Combine(root, "Decks", "One", "AAAA-Other.png"), [0]);
            Directory.CreateDirectory(Path.Combine(root, "Beasts", "Wolf"));
            File.WriteAllText(Path.Combine(root, "Beasts", "Wolf", "Wolf.json"),
                """{ "name": "Wolf", "description": "x", "cards": [ { "id": "wolf", "name": "Wolf", "cost": 1, "attack": 1, "defense": 1 } ] }""");

            using var data = new GameData(root);

            Assert.Equal(["AAAA-Alpha", "wolf"], data.LoadSets().Cards.Select(card => card.Id).Order(StringComparer.Ordinal));
            Assert.Equal(["AAAA-Alpha"], data.LoadCardArt().Keys);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    /// <summary>A library file that names no folder, or an art type with no dot, is refused with the file named.</summary>
    [Fact]
    public void AWrongLibraryFileIsRefused()
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        LibrarySettings library = data.LoadLibrary();
        Assert.Equal("Set", library.SetFolder);
        Assert.Contains("Library.json", Assert.Throws<InvalidDataException>(
            () => (library with { SetFolder = " " }).Validate("Card/Library.json")).Message);
        Assert.Throws<InvalidDataException>(() => (library with { ArtExtension = "png" }).Validate("Card/Library.json"));
    }
}

