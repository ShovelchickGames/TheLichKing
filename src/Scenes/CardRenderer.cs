// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLichKing.Data;
using TheLichKing.Rules;

namespace TheLichKing.Scenes;

/// <summary>Ways a card is drawn other than as a card on the board.</summary>
[Flags]
internal enum CardLook
{
    /// <summary>The full card, as on the board.</summary>
    Normal = 0,
    /// <summary>Rules text is drawn larger, as on a hovered or enlarged card.</summary>
    Large = 1,
    /// <summary>The simpler card of the hand view, with no picture.</summary>
    Compact = 2,
    /// <summary>The cost circle shows that the card cannot be played.</summary>
    CostBlocked = 4
}

/// <summary>Draws the face of a card: its frame, art, words and numbers, as the frames file and the board's settings say.</summary>
internal sealed class CardRenderer
{
    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly BoardSettings _settings;
    private readonly CardFrameSettings _frames;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _pixel;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _cardFont;
    private readonly Dictionary<string, string> _setIcons;
    private readonly Dictionary<string, string> _cardArt;
    private readonly RaritySettings _raritySettings;
    private readonly CardText _text;
    private readonly Dictionary<(Texture2D, float, float), Color> _frameInk = [];
    private bool _largeCard;
    private bool _compactCard;
    private bool _costBlocked;

    /// <summary>Gathers what cards are drawn with.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="settings">The board's settings.</param>
    /// <param name="frames">The card frames' settings.</param>
    /// <param name="sprites">The sprite batch the board draws with.</param>
    /// <param name="pixel">The board's white pixel.</param>
    /// <param name="rounded">The rounded shapes of the board.</param>
    /// <param name="cardFont">The font for words on cards.</param>
    /// <param name="setIcons">The icon of each set, by set code.</param>
    /// <param name="cardArt">The art of each card, by card id.</param>
    /// <param name="raritySettings">The rarities.</param>
    public CardRenderer(GraphicsDevice device, GameData data, BoardSettings settings, CardFrameSettings frames,
        SpriteBatch sprites, Texture2D pixel, RoundedShapes rounded, UiFont cardFont,
        Dictionary<string, string> setIcons, Dictionary<string, string> cardArt, RaritySettings raritySettings)
    {
        _device = device;
        _data = data;
        _settings = settings;
        _frames = frames;
        _sprites = sprites;
        _pixel = pixel;
        _rounded = rounded;
        _cardFont = cardFont;
        _setIcons = setIcons;
        _cardArt = cardArt;
        _raritySettings = raritySettings;
        _text = new CardText(cardFont.Width, settings.Text);
    }

    /// <summary>The words on cards, laid out.</summary>
    public CardText Text => _text;

    /// <summary>Draws a card's face.</summary>
    /// <param name="bounds">Where to draw the card.</param>
    /// <param name="card">The card to draw.</param>
    /// <param name="defense">The defense left after any damage.</param>
    /// <param name="face">The background colour.</param>
    /// <param name="ready">True for a creature that can attack this turn.</param>
    /// <param name="selected">True for the card being dragged.</param>
    /// <param name="tint">A brightness tint that applies to the entire card.</param>
    /// <param name="look">How the card is drawn, if not as a card on the board.</param>
    public void Draw(Rectangle bounds, CardDefinition card, int defense, Color face,
        bool ready = false, bool selected = false, Color? tint = null, CardLook look = CardLook.Normal)
    {
        _largeCard = look.HasFlag(CardLook.Large);
        _compactCard = look.HasFlag(CardLook.Compact);
        _costBlocked = look.HasFlag(CardLook.CostBlocked);
        try
        {
            DrawCard(bounds, card, defense, face, ready, selected, tint);
        }
        finally
        {
            _largeCard = false;
            _compactCard = false;
            _costBlocked = false;
        }
    }

    /// <summary>Draws a filled rectangle.</summary>
    private void Fill(Rectangle area, Color color) => _sprites.Draw(_pixel, area, color);

    /// <summary>
    /// Draws a card's face: an accent bar, type and cost, name, what a spell does, and a creature's numbers.
    /// </summary>
    /// <param name="bounds">Where to draw the card.</param>
    /// <param name="card">The card to draw.</param>
    /// <param name="defense">The defense left after any damage.</param>
    /// <param name="face">The background colour.</param>
    /// <param name="ready">True for a creature that can attack this turn.</param>
    /// <param name="selected">True for the card being dragged.</param>
    /// <param name="tint">A brightness tint that applies to the entire card.</param>
    private void DrawCard(Rectangle bounds, CardDefinition card, int defense, Color face,
        bool ready = false, bool selected = false, Color? tint = null)
    {
        if (card.Color is not null)
        {
            DrawFramedCard(bounds, card, defense, face, ready, selected, tint ?? Color.White);
            return;
        }

        CardColors colors = _settings.Colors.Card;
        CardStyle style = _settings.Style.Card;
        BoardText text = _settings.Text;
        bool spell = card.IsSpell;
        Color accent = spell ? colors.SpellAccent : colors.CreatureAccent;
        Color main = face == colors.Dimmed ? colors.Muted : colors.Text;

        _rounded.Fill(_sprites, bounds, _settings.Style.Corners.Card, Shade(face));
        _rounded.Outline(_sprites, bounds, _settings.Style.Corners.Card, _settings.Style.Borders.Card,
            Shade(selected ? colors.Selected : ready ? colors.Ready : colors.Edge));

        int inset = (int)MathF.Round(bounds.Width * style.InsetFraction);
        int width = bounds.Width - 2 * inset;
        int left = bounds.X + inset;
        Fill(new Rectangle(left, bounds.Y + style.AccentTop, width, style.AccentThickness),
            Shade(selected ? colors.Selected : accent));

        int y = bounds.Y + style.TypeTop;
        Line(Template.Fill(spell ? text.SpellType : text.CreatureType, ("cost", card.Cost)), y, style.DetailTextSize, accent);
        y += style.DetailLineHeight + style.TypeGap;
        foreach (string row in _cardFont.Wrap(card.Name, style.NameTextSize, width, style.NameLines))
        {
            Line(row, y, style.NameTextSize, main);
            y += style.NameLineHeight;
        }

        int bottom = bounds.Bottom - style.BottomMargin - style.NameLineHeight;
        if (spell)
        {
            string summary = _text.SpellSummary(card);
            // Under the room for a two line name, so that descriptions line up from card to card.
            y = bounds.Y + style.TypeTop + style.DetailLineHeight + style.DescriptionGap
                + style.NameLines * style.NameLineHeight;
            foreach (string row in _cardFont.Wrap(summary, style.DetailTextSize, width, style.DescriptionLines))
            {
                Line(row, y, style.DetailTextSize, colors.Muted);
                y += style.DetailLineHeight;
            }
        }
        else
        {
            string attack = Template.Fill(text.Stats, ("attack", card.Attack));
            Line(attack, bottom, style.NameTextSize, main);
            float after = _cardFont.Width(attack, style.NameTextSize);
            _cardFont.DrawLeft(_sprites, $"{defense}", new Vector2(left + after, bottom), style.NameTextSize,
                Shade(defense < card.Defense ? colors.Damaged : defense > card.Defense ? colors.Boosted : main));
        }

        if (ready && !spell)
        {
            int readySize = style.DetailTextSize - style.ReadySizeReduction;
            float label = _cardFont.Width(text.Ready, readySize);
            // Sits on the bottom line, at the right.
            _cardFont.DrawLeft(_sprites, text.Ready,
                new Vector2(bounds.Right - inset - label, bottom + style.ReadyDrop), readySize, Shade(colors.Ready));
        }

        Color Shade(Color color) => tint is { } shade ? Multiply(color, shade) : color;

        void Line(string words, int top, int size, Color color) =>
            _cardFont.DrawLeft(_sprites, words, new Vector2(left, top), size, Shade(color), width);
    }

    /// <summary>
    /// Draws a coloured card: its frame image, then its name, cost, type, rules text and numbers where the
    /// frame file says.
    /// </summary>
    /// <param name="bounds">Where to draw the card.</param>
    /// <param name="card">The card to draw; its colour picks the frame.</param>
    /// <param name="defense">The defense left after any damage.</param>
    /// <param name="face">The plain card colour that marks a sleeping or uncastable card.</param>
    /// <param name="ready">True for a creature that can attack this turn.</param>
    /// <param name="selected">True for the card being dragged.</param>
    /// <param name="brightness">The brightness tint for the whole card.</param>
    /// <exception cref="InvalidDataException">The card's colour has no frame.</exception>
    private void DrawFramedCard(Rectangle bounds, CardDefinition card, int defense, Color face,
        bool ready, bool selected, Color brightness)
    {
        CardFrameSettings frame = _frames;
        CardColors colors = _settings.Colors.Card;
        if (!frame.Frames.TryGetValue(card.Color!, out string? image))
        {
            throw new InvalidDataException(
                $"Card \"{card.Id}\" has the color \"{card.Color}\", but {_settings.CardFrames} has no frame for it.");
        }

        Color stateTint = face == colors.Dimmed ? frame.DimmedTint : face == colors.Spent ? frame.SpentTint : Color.White;
        Color tint = Multiply(stateTint, brightness);
        bool compact = _compactCard;
        Texture2D art = _data.LoadMippedTexture(_device, image);
        // The simpler card has no picture window: its bands of the frame are put together again, shorter.
        Func<float, float> place = y => y;
        if (compact)
            place = DrawCompactFrame(art, bounds, tint, !card.IsSpell, Color.White);
        else
            _sprites.Draw(art, bounds, tint);

        // A card with no attack and defense has no notch for them: it is filled in with the rules box's colour.
        if (card.IsSpell)
            FillNotch(art, bounds, tint, place);

        // A full card shows its art in the frame's picture window, cut to fill it.
        if (!compact && _cardArt.TryGetValue(card.Id, out string? artFile))
        {
            FrameWindow window = frame.ArtWindow;
            float unit = bounds.Width / frame.Width;
            var area = new Rectangle((int)MathF.Round(bounds.X + window.X * unit), (int)MathF.Round(bounds.Y + window.Y * unit),
                (int)MathF.Round(window.Width * unit), (int)MathF.Round(window.Height * unit));
            Texture2D picture = _data.LoadMippedTexture(_device, artFile);
            float fit = (float)area.Width / area.Height;
            int cutWidth = Math.Min(picture.Width, (int)MathF.Round(picture.Height * fit));
            int cutHeight = Math.Min(picture.Height, (int)MathF.Round(picture.Width / fit));
            var source = new Rectangle((picture.Width - cutWidth) / 2, (picture.Height - cutHeight) / 2, cutWidth, cutHeight);
            _sprites.Draw(picture, area, source, tint);
        }

        if (selected || ready)
            _rounded.Outline(_sprites, bounds, _settings.Style.Corners.Card, _settings.Style.Borders.Card,
                Multiply(selected ? colors.Selected : colors.Ready, brightness));

        float scale = bounds.Width / frame.Width;
        Color ink = Multiply(frame.TextColor, tint);
        bool spell = card.IsSpell;

        // Frame positions are baselines, as in an SVG; the font draws from the top of the line.
        Vector2 Top(float x, float baseline, float size) =>
            new(bounds.X + x * scale, bounds.Y + (baseline - size * _cardFont.BaselineFraction) * scale);

        FrameLine name = compact ? frame.Compact.Name : frame.Name;
        if (compact)
        {
            // Two lines of room, always, so every card in hand looks alike; a short name leaves the second empty.
            List<string> rows = CardText.SplitName(card.Name, frame.Compact.NameFirstLineCharacters);
            // Every line is the size the longest needs to fit, so the lines of one name match.
            float fit = rows.Min(row => Math.Min(1f,
                name.MaxWidth * scale / Math.Max(1f, _cardFont.Width(row, name.Size * scale))));
            for (int row = 0; row < rows.Count; row++)
            {
                _cardFont.DrawLeft(_sprites, rows[row],
                    Top(name.X, name.Y + row * frame.Compact.NameLineHeight, name.Size), name.Size * scale * fit, ink);
            }
        }
        else
        {
            _cardFont.DrawLeft(_sprites, card.Name, Top(name.X, name.Y, name.Size), name.Size * scale, ink,
                name.MaxWidth * scale);
        }

        FrameLine cost = frame.Cost;
        if (compact)
        {
            DrawCompactCostCircle(art, bounds, tint, ink);
            Vector2 middle = CompactCostMiddle(bounds);
            _cardFont.DrawMiddle(_sprites, $"{card.Cost}", middle, frame.Compact.CostSize * scale, ink);
        }
        else
        {
            if (_costBlocked)
            {
                // A dark red circle on the frame's own, just inside its ring.
                FrameCostDisc costDisc = _frames.CostDisc;
                float radius = cost.Size * costDisc.RadiusFraction * scale;
                Vector2 at = new(bounds.X + cost.X * scale, bounds.Y + (cost.Y - cost.Size * costDisc.RiseFraction) * scale);
                var disc = new Rectangle((int)MathF.Round(at.X - radius), (int)MathF.Round(at.Y - radius),
                    (int)MathF.Round(2 * radius), (int)MathF.Round(2 * radius));
                _rounded.Fill(_sprites, disc, disc.Width / 2, Multiply(frame.BlockedCostColor, tint));
            }

            _cardFont.DrawCentred(_sprites, $"{card.Cost}",
                Top(cost.X, cost.Y, cost.Size) + new Vector2(0, cost.Size * scale * _frames.CostDisc.TextDropFraction), cost.Size * scale, ink);
        }

        // A full card shows its set's icon at the right of the type bar; the card in hand has no room for it.
        if (!compact && _setIcons.TryGetValue(card.Id.Split('-')[0], out string? iconFile))
        {
            FrameIcon icon = frame.SetIcon;
            var area = new Rectangle((int)MathF.Round(bounds.X + icon.X * scale), (int)MathF.Round(bounds.Y + icon.Y * scale),
                (int)MathF.Round(icon.Size * scale), (int)MathF.Round(icon.Size * scale));
            RarityStyle? style = card.Rarity is { } rarity
                ? _raritySettings.Rarities.First(known => known.Name == rarity) : null;
            if (style is null)
            {
                _sprites.Draw(_data.LoadMippedTexture(_device, iconFile), area, tint);
            }
            else
            {
                // A card with a rarity has its set icon in the rarity's colours, on a picture with room for a glow:
                // drawn larger by that room, so the icon itself stays the same size.
                Texture2D painted = _data.LoadRarityIcon(_device, iconFile, _raritySettings, style);
                float grow = painted.Width / (float)_data.LoadTexture(_device, iconFile).Width;
                float room = area.Width * (grow - 1) / 2;
                _sprites.Draw(painted, new Rectangle(
                    (int)MathF.Round(area.X - room), (int)MathF.Round(area.Y - room),
                    (int)MathF.Round(area.Width * grow), (int)MathF.Round(area.Height * grow)), tint);
            }
        }

        FrameLine type = compact ? frame.Compact.Type : frame.Type;
        string kind = _text.KindText(card);
        if (compact)
            kind = _text.Ellipsize(kind, type.Size, type.MaxWidth);
        // In the hand view the type is centred between the lines above and below it.
        float typeBaseline = compact
            ? (place(frame.Compact.TypeBarTop) + place(frame.Compact.TypeBarBottom) + _cardFont.CapHeightFraction * type.Size) / 2
            : type.Y;
        _cardFont.DrawLeft(_sprites, kind, Top(type.X, typeBaseline, type.Size), type.Size * scale, ink,
            compact ? float.MaxValue : type.MaxWidth * scale);

        if (spell)
        {
            BoardText text = _settings.Text;
            string summary = _text.SpellSummary(card);
            FrameRules rules = compact ? frame.Compact.Rules : frame.Rules;
            int row = 0;
            List<string> lines;
            if (_largeCard && !compact)
                (rules, lines) = _text.FitLargeRules(summary, rules, frame.LargeRules);
            else
                lines = _text.WrapRules(summary, rules);
            if (compact)
                lines = _text.LimitRules(lines, rules, frame.Compact.RulesLines);
            foreach (string line in lines)
            {
                _cardFont.DrawLeft(_sprites, line,
                    Top(rules.X, rules.Y + row * rules.LineHeight, rules.Size), rules.Size * scale, ink);
                row++;
            }
        }
        else
        {
            FrameLine stats = compact ? frame.Compact.Stats : frame.Stats;
            string attack = Template.Fill(_settings.Text.Stats, ("attack", card.Attack));
            float size = stats.Size * scale;
            float total = _cardFont.Width(attack, size) + _cardFont.Width($"{defense}", size);
            Vector2 start = Top(stats.X, stats.Y, stats.Size) - new Vector2(total / 2, 0);
            _cardFont.DrawLeft(_sprites, attack, start, size, ink);
            Color number = defense < card.Defense ? frame.DamagedColor
                : defense > card.Defense ? frame.BoostedColor : frame.TextColor;
            _cardFont.DrawLeft(_sprites, $"{defense}", start + new Vector2(_cardFont.Width(attack, size), 0), size,
                Multiply(number, tint));
        }
    }

    /// <summary>
    /// Draws a frame without its picture window, in the bands the frames file cuts it into, and says where the
    /// parts of the full frame that remain now are.
    /// </summary>
    /// <param name="art">The frame image.</param>
    /// <param name="bounds">Where the card goes.</param>
    /// <param name="tint">The tint for the whole card.</param>
    /// <returns>A function from a height on the full frame, in frame units, to the same place on this card.</returns>
    private Func<float, float> DrawCompactFrame(Texture2D art, Rectangle bounds, Color tint, bool cutout, Color ink)
    {
        CardFrameSettings frame = _frames;
        FrameCompact compact = frame.Compact;
        float[] cuts = compact.Cuts;
        // How tall each band is on the new card: bands 1, 5 and 7 stretch, band 3 goes, the others stay as they are.
        float[] length = new float[cuts.Length - 1];
        for (int i = 0; i < length.Length; i++)
            length[i] = i == 3 ? 0 : cuts[i + 1] - cuts[i];

        length[1] += (compact.NameLines - 1) * compact.NameLineHeight;
        length[5] += compact.TypeExtra;
        length[7] += compact.RulesExtra;
        float[] start = new float[length.Length];
        for (int i = 1; i < length.Length; i++)
            start[i] = start[i - 1] + length[i - 1];

        float scale = bounds.Width / frame.Width;
        float pixels = art.Height / frame.Height;
        int Row(float units) => bounds.Y + (int)MathF.Round(units * scale);
        for (int i = 0; i < length.Length; i++)
        {
            if (i == 3)
                continue;

            int top = Row(start[i]);
            var from = new Rectangle(0, (int)MathF.Round(cuts[i] * pixels), art.Width,
                (int)MathF.Round((cuts[i + 1] - cuts[i]) * pixels));
            _sprites.Draw(art, new Rectangle(bounds.X, top, bounds.Width, Row(start[i] + length[i]) - top), from, tint);
        }

        // A height moves with the top of the band it is in.
        Func<float, float> place = y =>
        {
            for (int i = 0; i < length.Length; i++)
            {
                if (i != 3 && y >= cuts[i] && y < cuts[i + 1])
                    return start[i] + (y - cuts[i]) + 0;
            }

            return y;
        };

        return place;
    }

    /// <summary>Fills in the notch for attack and defense in the corner of the frame's rules box.</summary>
    /// <param name="art">The frame image.</param>
    /// <param name="bounds">Where the card goes.</param>
    /// <param name="tint">The tint for the whole card.</param>
    /// <param name="place">Where a height on the full frame is on this card.</param>
    private void FillNotch(Texture2D art, Rectangle bounds, Color tint, Func<float, float> place)
    {
        float scale = bounds.Width / _frames.Width;
        FrameNotch notch = _frames.Notch;
        Color box = Multiply(SampleFrame(art, notch.SampleX, notch.SampleY), tint);
        int left = bounds.X + (int)MathF.Round(notch.Left * scale);
        int top = bounds.Y + (int)MathF.Round(place(notch.Top) * scale);
        var area = new Rectangle(left, top, bounds.X + (int)MathF.Round(notch.Right * scale) - left,
            bounds.Y + (int)MathF.Round(place(notch.Bottom) * scale) - top);
        _rounded.Fill(_sprites, area, (int)MathF.Round(notch.CornerRadius * scale), box);
    }

    /// <summary>Reads one pixel of a frame image.</summary>
    /// <param name="art">The frame image.</param>
    /// <param name="x">Across, in frame units.</param>
    /// <param name="y">Down, in frame units.</param>
    /// <returns>Its colour.</returns>
    private Color SampleFrame(Texture2D art, float x, float y)
    {
        if (_frameInk.TryGetValue((art, x, y), out Color known))
            return known;

        var pixel = new Color[1];
        float pixels = art.Width / _frames.Width;
        art.GetData(0, new Rectangle((int)(x * pixels), (int)(y * pixels), 1, 1), pixel, 0, 1);
        return _frameInk[(art, x, y)] = pixel[0];
    }

    /// <summary>The middle of the larger cost circle: the card's margin in from its top and right edges.</summary>
    /// <param name="bounds">Where the card goes.</param>
    /// <returns>The point, in design pixels.</returns>
    private Vector2 CompactCostMiddle(Rectangle bounds)
    {
        FrameCompact compact = _frames.Compact;
        float radius = compact.CostRadius * bounds.Width / _frames.Width;
        return new Vector2(bounds.Right - compact.CostMargin - radius, bounds.Y + compact.CostMargin + radius);
    }

    /// <summary>
    /// Covers the frame's own cost circle with plain frame colour and draws a larger one, for the hand view.
    /// </summary>
    /// <param name="art">The frame image.</param>
    /// <param name="bounds">Where the card goes.</param>
    /// <param name="tint">The tint for the whole card.</param>
    /// <param name="ink">The colour of the ring.</param>
    private void DrawCompactCostCircle(Texture2D art, Rectangle bounds, Color tint, Color ink)
    {
        CardFrameSettings frame = _frames;
        FrameCompact compact = frame.Compact;
        float scale = bounds.Width / frame.Width;
        // The header's plain colour, just left of the circle.
        Color plain = SampleFrame(art, frame.Cost.X - compact.CostCoverOffset, frame.Cost.Y);

        float radius = frame.Cost.Size + 2;
        int left = bounds.X + (int)MathF.Floor((frame.Cost.X - radius) * scale);
        int top = bounds.Y + (int)MathF.Floor((frame.Cost.Y - radius) * scale);
        var old = new Rectangle(left, top, bounds.X + (int)MathF.Ceiling((frame.Cost.X + radius) * scale) - left,
            bounds.Y + (int)MathF.Ceiling((frame.Cost.Y + radius) * scale) - top);
        Fill(old, Multiply(plain, tint));

        float r = compact.CostRadius * scale;
        Vector2 middle = CompactCostMiddle(bounds);
        var ring = new Rectangle((int)MathF.Round(middle.X - r), (int)MathF.Round(middle.Y - r),
            (int)MathF.Round(2 * r), (int)MathF.Round(2 * r));
        if (_costBlocked)
            _rounded.Fill(_sprites, ring, ring.Width / 2, Multiply(frame.BlockedCostColor, tint));

        _rounded.Outline(_sprites, ring, ring.Width / 2, Math.Max(1, (int)MathF.Round(2 * scale)), ink);
    }

    /// <summary>Multiplies one colour by another, as a sprite tint does.</summary>
    private static Color Multiply(Color color, Color tint) => new(
        color.R * tint.R / 255, color.G * tint.G / 255, color.B * tint.B / 255, color.A * tint.A / 255);
}
