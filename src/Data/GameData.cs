// 261203_code
// 261203_documentation

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using TheLichKing.Rules;

namespace TheLichKing.Data;

/// <summary>Reads the files in the AppData folder that define the game. Owns loaded textures and sounds.</summary>
/// <param name="root">The path of the AppData folder.</param>
internal sealed class GameData(string root) : IDisposable
{
    // A missing or misspelled setting is an error, so a typo cannot be silently ignored.
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        NumberHandling = JsonNumberHandling.Strict,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new HexColorConverter(), new JsonStringEnumConverter() },
    };

    private readonly Dictionary<string, Texture2D> _textures = [];
    private readonly Dictionary<string, SoundEffect?> _sounds = [];

    /// <summary>Resolves an AppData path for assets read directly from disk.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The absolute asset path.</returns>
    internal string AssetPath(string file) => Path.GetFullPath(Path.Combine(root, file));

    /// <summary>Reads a JSON file.</summary>
    /// <typeparam name="T">The shape of the file.</typeparam>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The file's contents.</returns>
    /// <exception cref="InvalidDataException">
    /// The file is empty, or is not valid JSON for <typeparamref name="T"/>.
    /// </exception>
    public T Load<T>(string file)
    {
        string path = Path.GetFullPath(Path.Combine(root, file));
        try
        {
            using FileStream stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<T>(stream, Options)
                ?? throw new InvalidDataException($"{path} is empty.");
        }
        catch (JsonException error)
        {
            throw new InvalidDataException(Describe(path, error), error);
        }
    }

    /// <summary>Says which file is wrong, at which line, and why.</summary>
    /// <param name="path">The file.</param>
    /// <param name="error">What the JSON reader found.</param>
    /// <returns>The message shown to the person who has to fix it.</returns>
    private static string Describe(string path, JsonException error)
    {
        // The reader counts lines from zero, and repeats its position at the end of its message.
        string reason = error.Message;
        foreach (string position in new[] { " Path: ", " LineNumber: " })
        {
            int at = reason.IndexOf(position, StringComparison.Ordinal);
            if (at >= 0)
                reason = reason[..at];
        }

        string line = error.LineNumber is { } number ? $", line {number + 1}" : "";
        return $"{path}{line} is not valid.\n{reason}";
    }

    /// <summary>
    /// Reads every set in the set folder and the cards each mob owns as one library, so a new set or mob only
    /// needs its file.
    /// </summary>
    /// <returns>The cards of all the sets and mobs.</returns>
    /// <exception cref="InvalidDataException">
    /// Card/Library.json is wrong, there are no cards, two cards share an id, or a card names a rarity that Card/Rarities.json does not list.
    /// </exception>
    public CardSet LoadSets()
    {
        Dictionary<string, (CardDefinition Card, string File)> cards = [];
        Dictionary<string, (CardDefinition Card, string File)> byName = [];
        string[]? rarities = null;
        void Add(string file, IEnumerable<CardDefinition> found)
        {
            foreach (CardDefinition card in found)
            {
                // A rarity is read from its file only when a card names one, and must be one it lists.
                if (card.Rarity is { } rarity)
                {
                    rarities ??= [.. LoadRarities().Rarities.Select(style => style.Name)];
                    if (!rarities.Contains(rarity, StringComparer.Ordinal))
                    {
                        throw new InvalidDataException(
                            $"{file}: the card \"{card.Id}\" has the rarity \"{rarity}\"; Card/Rarities.json lists {string.Join(", ", rarities)}.");
                    }
                }

                if (!cards.TryAdd(card.Id, (card, file)))
                {
                    throw new InvalidDataException(
                        $"{file} repeats the card id \"{card.Id}\" already in {cards[card.Id].File}.");
                }

                // A card printed in several sets is one card: the same in everything that plays.
                if (byName.TryGetValue(card.Name, out var known))
                {
                    if (card.DifferenceFrom(known.Card) is { } difference)
                    {
                        throw new InvalidDataException(
                            $"{file}: the card \"{card.Name}\" (\"{card.Id}\") is not the same card as \"{known.Card.Id}\" in "
                            + $"{known.File}: {difference} differs. A card with the same name in more than one set must have "
                            + "the same cost, stats, type, color, subtype and effects; only art, frame and flavor text may differ.");
                    }
                }
                else
                {
                    byName[card.Name] = (card, file);
                }
            }
        }

        // A set lives in its own folder, with its art: Set/<Name>/<Name>.json.
        LibrarySettings library = LoadLibrary();
        string sets = Path.Combine(root, library.SetFolder);
        Dictionary<string, string> codes = [];
        foreach (string folder in Directory.Exists(sets)
            ? Directory.GetDirectories(sets).Order(StringComparer.Ordinal).AsEnumerable() : Array.Empty<string>())
        {
            string setName = Path.GetFileName(folder);
            string file = $"{library.SetFolder}/{setName}/{setName}.json";
            if (!File.Exists(Path.Combine(root, file)))
                continue;

            SetFile set = Load<SetFile>(file).Validate(file);
            if (!codes.TryAdd(set.Code, file))
            {
                throw new InvalidDataException($"{file} has the set code \"{set.Code}\", already used by {codes[set.Code]}.");
            }

            Add(file, set.Cards);
        }

        // The cards a mob owns: Mob/<Name>/<Name>.json with a "cards" list.
        foreach (string ownerFolder in library.OwnerFolders)
        {
            string owners = Path.Combine(root, ownerFolder);
            foreach (string folder in Directory.Exists(owners)
                ? Directory.GetDirectories(owners).Order(StringComparer.Ordinal).AsEnumerable() : Array.Empty<string>())
            {
                string name = Path.GetFileName(folder);
                string file = $"{ownerFolder}/{name}/{name}.json";
                if (File.Exists(Path.Combine(root, file)) && Load<CharacterData>(file).Cards is { } owned)
                    Add(file, owned);
            }
        }

        return cards.Count > 0
            ? new CardSet([.. cards.Values.Select(entry => entry.Card)])
            : throw new InvalidDataException($"{root} has no cards in {string.Join(", ", [library.SetFolder, .. library.OwnerFolders])}.");
    }

    /// <summary>Reads where the game's cards are kept.</summary>
    /// <returns>The folders of the sets and of those that own cards, and the type of the cards' art.</returns>
    /// <exception cref="InvalidDataException">Card/Library.json is missing or is not valid.</exception>
    public LibrarySettings LoadLibrary() => Load<LibrarySettings>("Card/Library.json").Validate("Card/Library.json");

    /// <summary>Reads the official rarities, from the most common to the rarest, and how their set icons look.</summary>
    /// <returns>The rarities and the numbers their icons share.</returns>
    /// <exception cref="InvalidDataException">Card/Rarities.json is missing or is not a valid list of rarities.</exception>
    public RaritySettings LoadRarities() => Load<RaritySettings>("Card/Rarities.json").Validate("Card/Rarities.json");

    /// <summary>Reads one side's deck from the cards in all the sets, and checks it against the rules.</summary>
    /// <param name="side">The files the side uses.</param>
    /// <param name="rules">The rules giving the deck size.</param>
    /// <param name="library">The cards of all the sets, if already read with <see cref="LoadSets"/>; read here if null.</param>
    /// <returns>The cards in the deck.</returns>
    /// <exception cref="InvalidDataException">
    /// The deck is in neither or both of the character file and a deck file, or it is not a valid deck.
    /// </exception>
    public List<CardDefinition> LoadDeck(SideSettings side, GameRules rules, CardSet? library = null)
    {
        CharacterData character = Load<CharacterData>(side.Character);
        character.Validate(side.Character, Load<CardFrameSettings>(Load<BoardSettings>("GameBoard/GameBoard.json").CardFrames).Frames.Keys);
        DeckEntry[]? own = character.Deck;
        if ((own is null) == (side.Deck is null))
        {
            throw new InvalidDataException(
                $"{side.Character} needs a \"deck\", or Match.json needs a deck file for it, but not both.");
        }

        DeckList deck = own is null ? Load<DeckList>(side.Deck!) : new DeckList(own);
        return deck.Build(library ?? LoadSets(), rules.DeckSize, side.Deck ?? side.Character, rules.MaxCopies);
    }

    /// <summary>Finds the icon of every set that has one.</summary>
    /// <returns>The path inside AppData of each icon image, by the set's code.</returns>
    /// <exception cref="InvalidDataException">A set names an icon that is not in its folder.</exception>
    public Dictionary<string, string> LoadSetIcons()
    {
        Dictionary<string, string> icons = [];
        LibrarySettings library = LoadLibrary();
        string sets = Path.Combine(root, library.SetFolder);
        foreach (string folder in Directory.Exists(sets)
            ? Directory.GetDirectories(sets).Order(StringComparer.Ordinal).AsEnumerable() : Array.Empty<string>())
        {
            string setName = Path.GetFileName(folder);
            string file = $"{library.SetFolder}/{setName}/{setName}.json";
            if (!File.Exists(Path.Combine(root, file)))
                continue;

            SetFile set = Load<SetFile>(file);
            if (set.Icon is null)
                continue;

            string icon = $"{library.SetFolder}/{setName}/{set.Icon}";
            if (!File.Exists(Path.Combine(root, icon)))
                throw new InvalidDataException($"{file} has the icon \"{set.Icon}\", but {icon} does not exist.");
            icons[set.Code] = icon;
        }

        return icons;
    }

    /// <summary>Finds the art of every card that has some: an image named for the card's id in its set's folder.</summary>
    /// <returns>The path inside AppData of each card's art image, by the card's id.</returns>
    public Dictionary<string, string> LoadCardArt()
    {
        Dictionary<string, string> art = [];
        LibrarySettings library = LoadLibrary();
        string sets = Path.Combine(root, library.SetFolder);
        foreach (string folder in Directory.Exists(sets)
            ? Directory.GetDirectories(sets).Order(StringComparer.Ordinal).AsEnumerable() : Array.Empty<string>())
        {
            string setName = Path.GetFileName(folder);
            foreach (string image in Directory.GetFiles(folder, "*" + library.ArtExtension))
                art.TryAdd(Path.GetFileNameWithoutExtension(image), $"{library.SetFolder}/{setName}/{Path.GetFileName(image)}");
        }

        return art;
    }

    /// <summary>Reads how a side plays when the computer controls it.</summary>
    /// <param name="side">The files the side uses.</param>
    /// <returns>The behaviour in the side's character file.</returns>
    /// <exception cref="InvalidDataException">
    /// The file has no behaviour, or it does not rank every kind of slot once.
    /// </exception>
    public OpponentBehavior LoadBehavior(SideSettings side) =>
        (Load<CharacterData>(side.Character).Behavior
            ?? throw new InvalidDataException($"{side.Character} needs a \"behavior\" to play as the opponent."))
        .Validate(side.Character);

    /// <summary>Loads an image, or returns it if already loaded.</summary>
    /// <param name="device">The graphics device to load it on.</param>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The texture, which this loader disposes.</returns>
    /// <exception cref="InvalidDataException">The file is not an image the game can read.</exception>
    public Texture2D LoadTexture(GraphicsDevice device, string file)
    {
        if (!_textures.TryGetValue(file, out Texture2D? texture))
        {
            using FileStream stream = File.OpenRead(Path.Combine(root, file));
            try
            {
                texture = Texture2D.FromStream(device, stream, DefaultColorProcessors.PremultiplyAlpha);
            }
            catch (Exception error) when (error is InvalidOperationException or ArgumentException)
            {
                throw new InvalidDataException(
                    $"{Path.GetFullPath(Path.Combine(root, file))} is not an image the game can read.\n{error.Message}", error);
            }
            _textures.Add(file, texture);
        }

        return texture;
    }

    /// <summary>
    /// Loads an image with smaller copies of itself (mipmaps), so that it stays clean when it is drawn much
    /// smaller than it is, as a card frame is.
    /// </summary>
    /// <param name="device">The graphics device to load it on.</param>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The texture, which this loader disposes.</returns>
    /// <exception cref="InvalidDataException">The file is not an image the game can read.</exception>
    public Texture2D LoadMippedTexture(GraphicsDevice device, string file)
    {
        string key = $"{file}|mipmaps";
        if (_textures.TryGetValue(key, out Texture2D? mipped))
            return mipped;

        Texture2D source = LoadTexture(device, file);
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        mipped = CreateMipped(device, source.Width, source.Height, pixels);
        _textures.Add(key, mipped);
        return mipped;
    }

    /// <summary>Loads a set icon painted in a rarity's colours, with mipmaps, or returns it if already made.</summary>
    /// <param name="device">The graphics device to make it on.</param>
    /// <param name="file">The icon's path inside AppData.</param>
    /// <param name="rarities">The rarity settings.</param>
    /// <param name="style">The rarity to paint it for.</param>
    /// <returns>
    /// The texture, which this loader disposes. It is larger than the icon by <see cref="RarityIcon.Padding"/> on every
    /// side, to leave room for a glow.
    /// </returns>
    public Texture2D LoadRarityIcon(GraphicsDevice device, string file, RaritySettings rarities, RarityStyle style)
    {
        string key = $"{file}|rarity|{style.Name}";
        if (_textures.TryGetValue(key, out Texture2D? icon))
            return icon;

        Texture2D source = LoadTexture(device, file);
        var pixels = new Color[source.Width * source.Height];
        source.GetData(pixels);
        int size = source.Width;
        if (source.Height != size)
            throw new InvalidDataException($"{Path.GetFullPath(Path.Combine(root, file))} must be square to be a set icon.");

        int canvas = size + 2 * RarityIcon.Padding(size, rarities);
        icon = CreateMipped(device, canvas, canvas, RarityIcon.Paint(pixels, size, rarities, style));
        _textures.Add(key, icon);
        return icon;
    }

    // A texture of the given pixels (premultiplied) with each smaller copy of it after the first.
    internal static Texture2D CreateMipped(GraphicsDevice device, int width, int height, Color[] level)
    {
        var mipped = new Texture2D(device, width, height, mipmap: true, SurfaceFormat.Color);
        for (int i = 0; ; i++)
        {
            mipped.SetData(i, null, level, 0, width * height);
            if (width == 1 && height == 1)
                break;

            // Each pixel of the next level is the average of up to four above it. The colours are premultiplied.
            int smallWidth = Math.Max(1, width / 2);
            int smallHeight = Math.Max(1, height / 2);
            var smaller = new Color[smallWidth * smallHeight];
            for (int y = 0; y < smallHeight; y++)
            {
                for (int x = 0; x < smallWidth; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int dy = 0; dy < 2 && y * 2 + dy < height; dy++)
                    {
                        for (int dx = 0; dx < 2 && x * 2 + dx < width; dx++)
                        {
                            Color c = level[(y * 2 + dy) * width + x * 2 + dx];
                            r += c.R;
                            g += c.G;
                            b += c.B;
                            a += c.A;
                            n++;
                        }
                    }

                    smaller[y * smallWidth + x] = new Color((byte)((r + n / 2) / n), (byte)((g + n / 2) / n),
                        (byte)((b + n / 2) / n), (byte)((a + n / 2) / n));
                }
            }

            level = smaller;
            width = smallWidth;
            height = smallHeight;
        }

        return mipped;
    }

    /// <summary>Loads or reuses a WAV sound effect owned by this loader.</summary>
    /// <param name="file">The path inside AppData.</param>
    /// <returns>The loaded sound, or null if there is no audio device.</returns>
    public SoundEffect? LoadSound(string file)
    {
        if (_sounds.TryGetValue(file, out SoundEffect? sound))
            return sound;

        string path = Path.Combine(root, file);
        using FileStream stream = File.OpenRead(path);
        try
        {
            sound = SoundEffect.FromStream(stream);
        }
        catch (NoAudioHardwareException)
        {
            sound = null;
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or NotSupportedException)
        {
            throw new InvalidDataException(
                $"{Path.GetFullPath(path)} is not a WAV sound the game can read.\n{error.Message}", error);
        }

        _sounds.Add(file, sound);
        return sound;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (Texture2D texture in _textures.Values)
            texture.Dispose();
        _textures.Clear();
        foreach (SoundEffect? sound in _sounds.Values)
            sound?.Dispose();
        _sounds.Clear();
    }

    /// <summary>Reads colours written as "#RRGGBB".</summary>
    private sealed class HexColorConverter : JsonConverter<Color>
    {
        /// <inheritdoc/>
        public override Color Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options)
        {
            string? text = reader.GetString();
            if (text is ['#', .. var digits] && digits.Length == 6
                && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint rgb))
            {
                return new Color((int)(rgb >> 16), (int)(rgb >> 8) & 255, (int)rgb & 255);
            }

            throw new JsonException($"\"{text}\" is not a colour in the form #RRGGBB.");
        }

        /// <inheritdoc/>
        public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options) =>
            writer.WriteStringValue($"#{value.R:X2}{value.G:X2}{value.B:X2}");
    }
}
