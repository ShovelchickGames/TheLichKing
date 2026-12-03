// 261203_code
// 261203_documentation

using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StbTrueTypeSharp;
using TheLichKing.Data;

namespace TheLichKing;

/// <summary>
/// Draws text from a TrueType font, rasterized at run time at the size the text really is on screen, so that
/// it is as sharp as the screen allows however large a card or the window is. Each size gets its own set of
/// letter images, made when a letter is first drawn. Where the text is not turned, each letter is also placed
/// on a whole screen pixel. How far apart letters are does not depend on the screen size, so a line wraps
/// and fits the same way at every size.
/// </summary>
internal sealed unsafe class UiFont : IDisposable
{
    // Letter images are made at a size in steps of this part of a pixel; the rest is the sprite batch's scaling.
    private const int StepsPerPixel = 8;
    // A page is about eight times the text's pixel size across, rounded up to a power of two, so that small text does
    // not take a large image; it is never smaller or larger than these.
    private const int MinPageSize = 64;
    private const int MaxPageSize = 512;
    // Sizes not drawn for this long are freed once there are more than MaxSizes of them.
    private const long UnusedMilliseconds = 3000;
    private const int MaxSizes = 16;
    // Dragging a window edge asks for a new size every frame, so there is also a limit on how many are kept: past it,
    // sizes not drawn for this long are freed. A frame is far shorter, and a size is only drawn within its own frame.
    private const int HardMaxSizes = 96;
    private const long HardUnusedMilliseconds = 500;

    private readonly GraphicsDevice _device;
    private readonly byte[] _file;
    private readonly GCHandle _pin;
    private readonly StbTrueType.stbtt_fontinfo _info = new();
    private readonly float _unitsPerEm;
    private readonly Dictionary<char, float> _advances = [];
    private readonly Dictionary<int, Strike> _strikes = [];
    private Vector2 _offset;
    private float _scale = 1;
    private bool _snap = true;

    /// <summary>How far down a line its baseline is, as a part of the text size.</summary>
    public float BaselineFraction { get; }

    /// <summary>The height of a capital letter or digit, as a part of the text size.</summary>
    public float CapHeightFraction { get; }

    /// <summary>The height of a line, as a part of the text size.</summary>
    public float LineHeightFraction { get; }

    /// <summary>Loads a font file.</summary>
    /// <param name="device">The graphics device the letter images are made on.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The font settings file's path inside AppData.</param>
    /// <exception cref="InvalidDataException">The font file is missing or is not a TrueType font.</exception>
    public UiFont(GraphicsDevice device, GameData data, string file)
    {
        _device = device;
        FontFile settings = data.Load<FontFile>(file);
        string path = data.AssetPath(settings.File);
        try
        {
            _file = File.ReadAllBytes(path);
        }
        catch (IOException error)
        {
            throw new InvalidDataException($"{path} (named by {file}) cannot be read.\n{error.Message}", error);
        }

        _pin = GCHandle.Alloc(_file, GCHandleType.Pinned);
        if (StbTrueType.stbtt_InitFont(_info, (byte*)_pin.AddrOfPinnedObject(), 0) == 0)
        {
            _pin.Free();
            throw new InvalidDataException($"{path} (named by {file}) is not a TrueType font the game can read.");
        }

        _unitsPerEm = 1 / StbTrueType.stbtt_ScaleForMappingEmToPixels(_info, 1);
        int ascent, descent, gap;
        StbTrueType.stbtt_GetFontVMetrics(_info, &ascent, &descent, &gap);
        BaselineFraction = settings.BaselineFraction ?? ascent / _unitsPerEm;
        int left, bottom, right, top;
        StbTrueType.stbtt_GetCodepointBox(_info, '0', &left, &bottom, &right, &top);
        CapHeightFraction = top / _unitsPerEm;
        LineHeightFraction = settings.LineHeightFraction ?? (ascent - descent) / _unitsPerEm;
    }

    /// <summary>
    /// Says how text is placed on the screen, so that letters are made at the size they will be and set on
    /// whole pixels. Call it whenever the sprite batch's transform changes.
    /// </summary>
    /// <param name="transform">The matrix the sprite batch is begun with.</param>
    public void SetTransform(Matrix transform)
    {
        _scale = MathF.Sqrt(transform.M11 * transform.M11 + transform.M12 * transform.M12);
        _offset = new Vector2(transform.M41, transform.M42);
        // Only text that is drawn straight can sit on the pixel grid.
        _snap = MathF.Abs(transform.M12) < 1e-4f && MathF.Abs(transform.M21) < 1e-4f && transform.M11 > 0;
    }

    /// <summary>Measures a line of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The text size.</param>
    /// <returns>The width of the line.</returns>
    public float Width(string text, float size)
    {
        float total = 0;
        foreach (char c in text)
            total += Advance(c);
        return total * size;
    }

    /// <summary>Draws one line centred on a point, shrunk if needed to fit the width.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="centre">The point to centre on.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    public void DrawCentred(SpriteBatch sprites, string text, Vector2 centre, float size, Color color,
        float maxWidth = float.MaxValue)
    {
        float width = Width(text, size);
        if (width > maxWidth)
        {
            size *= maxWidth / width;
            width = maxWidth;
        }

        Draw(sprites, text, new Vector2(centre.X - width / 2, centre.Y - LineHeightFraction * size / 2), size, color);
    }

    /// <summary>
    /// Draws one line of capitals or digits with the middle of their height, and the middle of the line's
    /// width, on a point, shrunk if needed to fit the width.
    /// </summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="centre">The point to centre on.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    public void DrawMiddle(SpriteBatch sprites, string text, Vector2 centre, float size, Color color,
        float maxWidth = float.MaxValue)
    {
        float width = Width(text, size);
        if (width > maxWidth)
        {
            size *= maxWidth / width;
            width = maxWidth;
        }

        float top = centre.Y + CapHeightFraction * size / 2 - BaselineFraction * size;
        Draw(sprites, text, new Vector2(centre.X - width / 2, top), size, color);
    }

    /// <summary>
    /// Draws one line of capitals or digits with the middle of its visible ink, across and up and down, on a
    /// point. The glyphs' own side bearings and overshoots count, so it is the numbers themselves that are
    /// centred, not the space the font sets aside for them.
    /// </summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="centre">The point the ink is centred on.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    public void DrawInked(SpriteBatch sprites, string text, Vector2 centre, float size, Color color)
    {
        (float left, float right, float bottom, float top) = InkBox(text);
        float top0 = centre.Y + (top + bottom) / 2 * size - BaselineFraction * size;
        Draw(sprites, text, new Vector2(centre.X - (left + right) / 2 * size, top0), size, color);
    }

    /// <summary>
    /// The ink of a line at size one, in ems: the left and right edges from where the line starts, and the
    /// bottom and top above the baseline.
    /// </summary>
    private (float Left, float Right, float Bottom, float Top) InkBox(string text)
    {
        float pen = 0, left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
        foreach (char c in text)
        {
            int l, b, r, t;
            StbTrueType.stbtt_GetCodepointBox(_info, c, &l, &b, &r, &t);
            left = Math.Min(left, pen + l / _unitsPerEm);
            right = Math.Max(right, pen + r / _unitsPerEm);
            bottom = Math.Min(bottom, b / _unitsPerEm);
            top = Math.Max(top, t / _unitsPerEm);
            pen += Advance(c);
        }

        return (left, right, bottom, top);
    }

    /// <summary>
    /// Like <see cref="DrawMiddle"/>, but with the line turned about its middle, for text that follows a curve.
    /// Turned text is not placed on whole pixels.
    /// </summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="centre">The point to centre on.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="rotation">The turn in radians, clockwise.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    public void DrawMiddleTurned(SpriteBatch sprites, string text, Vector2 centre, float size, Color color,
        float rotation, float maxWidth = float.MaxValue)
    {
        float width = Width(text, size);
        if (width > maxWidth)
        {
            size *= maxWidth / width;
            width = maxWidth;
        }

        float wanted = size * _scale;
        if (wanted < 1 || text.Length == 0)
            return;

        Strike strike = GetStrike(wanted);
        float ratio = wanted / strike.Pixels;
        float cos = MathF.Cos(rotation);
        float sin = MathF.Sin(rotation);
        Vector2 middle = centre * _scale + _offset;
        // Positions are measured from the middle of the digits' height and the line's width, then turned.
        float pen = -width * _scale / 2;
        float baseline = CapHeightFraction * wanted / 2;
        foreach (char c in text)
        {
            Letter letter = strike.Get(c);
            if (letter.Page is not null)
            {
                var local = new Vector2(pen + letter.Left * ratio, baseline + letter.Top * ratio);
                Vector2 corner = middle + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos);
                sprites.Draw(letter.Page.Image, (corner - _offset) / _scale, letter.Source, color, rotation,
                    Vector2.Zero, ratio / _scale, SpriteEffects.None, 0);
            }

            pen += Advance(c) * wanted;
        }
    }

    /// <summary>
    /// Draws one line of capitals or digits along a circle, each letter set on the circle and turned to follow
    /// it, upright: at the top the letters' feet point at the circle's centre, at the bottom their tops do, so the
    /// text reads left to right at either place. The middle of the digits' height sits on the radius.
    /// </summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="circleCentre">The circle's centre.</param>
    /// <param name="radius">The radius the middle of the digits follows.</param>
    /// <param name="atTop">True for the top of the circle, false for the bottom.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The length along the arc the text is shrunk to fit.</param>
    public void DrawOnArc(SpriteBatch sprites, string text, Vector2 circleCentre, float radius, bool atTop,
        float size, Color color, float maxWidth = float.MaxValue)
    {
        float width = Width(text, size);
        if (width > maxWidth)
        {
            size *= maxWidth / width;
            width = maxWidth;
        }

        float wanted = size * _scale;
        if (wanted < 1 || text.Length == 0)
            return;

        Strike strike = GetStrike(wanted);
        float ratio = wanted / strike.Pixels;
        Vector2 middle = circleCentre * _scale + _offset;
        float pixelRadius = radius * _scale;
        float baseline = CapHeightFraction * wanted / 2;
        float pen = -width * _scale / 2;
        foreach (char c in text)
        {
            float advance = Advance(c) * wanted;
            Letter letter = strike.Get(c);
            if (letter.Page is not null)
            {
                // The letter's cell is centred on the circle at the angle its middle is along the arc.
                float angle = (pen + advance / 2) / pixelRadius;
                float turn = atTop ? angle : -angle;
                Vector2 spot = atTop
                    ? new Vector2(MathF.Sin(angle), -MathF.Cos(angle))
                    : new Vector2(MathF.Sin(angle), MathF.Cos(angle));
                var local = new Vector2(letter.Left * ratio - advance / 2, baseline + letter.Top * ratio);
                float cos = MathF.Cos(turn);
                float sin = MathF.Sin(turn);
                Vector2 corner = middle + spot * pixelRadius
                    + new Vector2(local.X * cos - local.Y * sin, local.X * sin + local.Y * cos);
                sprites.Draw(letter.Page.Image, (corner - _offset) / _scale, letter.Source, color, turn,
                    Vector2.Zero, ratio / _scale, SpriteEffects.None, 0);
            }

            pen += advance;
        }
    }

    /// <summary>Draws one line from its top left corner, shrunk if needed to fit the width.</summary>
    /// <param name="sprites">A sprite batch that has begun.</param>
    /// <param name="text">The text.</param>
    /// <param name="topLeft">The line's top left corner.</param>
    /// <param name="size">The text size.</param>
    /// <param name="color">The text colour.</param>
    /// <param name="maxWidth">The width the text is shrunk to fit.</param>
    public void DrawLeft(SpriteBatch sprites, string text, Vector2 topLeft, float size, Color color,
        float maxWidth = float.MaxValue)
    {
        float width = Width(text, size);
        if (width > maxWidth)
            size *= maxWidth / width;

        Draw(sprites, text, topLeft, size, color);
    }

    /// <summary>Breaks text into lines at its spaces.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The text size.</param>
    /// <param name="maxWidth">The width of a line.</param>
    /// <param name="maxLines">The most lines; the last takes whatever is left.</param>
    /// <returns>The lines. A single word wider than a line is not broken.</returns>
    public List<string> Wrap(string text, float size, float maxWidth, int maxLines)
    {
        List<string> lines = [];
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (lines.Count > 0 && (lines.Count == maxLines || Width($"{lines[^1]} {word}", size) <= maxWidth))
                lines[^1] = $"{lines[^1]} {word}";
            else
                lines.Add(word);
        }

        return lines;
    }

    /// <summary>Frees the letter images and the font.</summary>
    public void Dispose()
    {
        foreach (Strike strike in _strikes.Values)
            strike.Dispose();
        _strikes.Clear();
        if (_pin.IsAllocated)
            _pin.Free();
    }

    /// <summary>Draws a line whose size already fits.</summary>
    private void Draw(SpriteBatch sprites, string text, Vector2 topLeft, float size, Color color)
    {
        float wanted = size * _scale;
        if (wanted < 1 || text.Length == 0)
            return;

        Strike strike = GetStrike(wanted);
        // The letters are a hair larger or smaller than the screen size wanted; this brings them to it.
        float ratio = wanted / strike.Pixels;
        Vector2 pen = topLeft * _scale + _offset;
        float baseline = pen.Y + BaselineFraction * wanted;
        foreach (char c in text)
        {
            Letter letter = strike.Get(c);
            if (letter.Page is not null)
            {
                var corner = new Vector2(pen.X + letter.Left * ratio, baseline + letter.Top * ratio);
                if (_snap)
                    corner = new Vector2(MathF.Round(corner.X), MathF.Round(corner.Y));
                sprites.Draw(letter.Page.Image, (corner - _offset) / _scale, letter.Source, color, 0, Vector2.Zero,
                    ratio / _scale, SpriteEffects.None, 0);
            }

            pen.X += Advance(c) * wanted;
        }
    }

    /// <summary>How far a letter moves the pen, as a part of the text size.</summary>
    private float Advance(char c)
    {
        if (!_advances.TryGetValue(c, out float advance))
        {
            int glyph = GlyphIndex(c);
            int width, bearing;
            StbTrueType.stbtt_GetGlyphHMetrics(_info, glyph, &width, &bearing);
            _advances[c] = advance = width / _unitsPerEm;
        }

        return advance;
    }

    /// <summary>Finds a letter in the font, or the question mark if the font has no such letter.</summary>
    private int GlyphIndex(char c)
    {
        int glyph = StbTrueType.stbtt_FindGlyphIndex(_info, c);
        return glyph != 0 || c == '?' ? glyph : StbTrueType.stbtt_FindGlyphIndex(_info, '?');
    }

    /// <summary>Gets the letter images for a size, freeing old sizes that are no longer drawn.</summary>
    private Strike GetStrike(float pixels)
    {
        int key = Math.Max(1, (int)MathF.Round(pixels * StepsPerPixel));
        long now = Environment.TickCount64;
        if (!_strikes.TryGetValue(key, out Strike? strike))
        {
            if (_strikes.Count >= MaxSizes)
                Free(now, UnusedMilliseconds);
            if (_strikes.Count >= HardMaxSizes)
                Free(now, HardUnusedMilliseconds);

            _strikes[key] = strike = new Strike(this, key / (float)StepsPerPixel);
        }

        strike.LastUsed = now;
        return strike;
    }

    /// <summary>Frees the letter images of the sizes not drawn for a time.</summary>
    /// <param name="now">The time now, in milliseconds.</param>
    /// <param name="unused">How long a size must have gone undrawn.</param>
    private void Free(long now, long unused)
    {
        foreach (int old in _strikes.Where(pair => now - pair.Value.LastUsed > unused).Select(pair => pair.Key).ToList())
        {
            _strikes[old].Dispose();
            _strikes.Remove(old);
        }
    }

    /// <summary>One letter's place in an image, and how far its corner is from where the pen is.</summary>
    private readonly record struct Letter(Page? Page, Rectangle Source, int Left, int Top);

    /// <summary>An image that letters are packed into, row by row.</summary>
    private sealed class Page(GraphicsDevice device, int size) : IDisposable
    {
        public Texture2D Image { get; } = new(device, size, size);
        public int X { get; set; }
        public int Y { get; set; }
        public int RowHeight { get; set; }
        public int Size => Image.Width;

        public void Dispose() => Image.Dispose();
    }

    /// <summary>All the letters made at one size.</summary>
    private sealed class Strike : IDisposable
    {
        private readonly UiFont _font;
        private readonly float _scale;
        private readonly Dictionary<char, Letter> _letters = [];
        private readonly List<Page> _pages = [];

        public Strike(UiFont font, float pixels)
        {
            _font = font;
            Pixels = pixels;
            _scale = StbTrueType.stbtt_ScaleForMappingEmToPixels(font._info, pixels);
        }

        public float Pixels { get; }
        public long LastUsed { get; set; }

        public Letter Get(char c)
        {
            if (!_letters.TryGetValue(c, out Letter letter))
                _letters[c] = letter = Make(c);
            return letter;
        }

        /// <summary>Makes a letter's image, clear of its neighbours by a transparent pixel on every side.</summary>
        private Letter Make(char c)
        {
            StbTrueType.stbtt_fontinfo info = _font._info;
            int glyph = _font.GlyphIndex(c);
            int x0, y0, x1, y1;
            StbTrueType.stbtt_GetGlyphBitmapBox(info, glyph, _scale, _scale, &x0, &y0, &x1, &y1);
            int width = x1 - x0;
            int height = y1 - y0;
            if (width <= 0 || height <= 0)
                return default;

            var coverage = new byte[width * height];
            fixed (byte* output = coverage)
                StbTrueType.stbtt_MakeGlyphBitmap(info, output, width, height, width, _scale, _scale, glyph);

            // The image is premultiplied, as the sprite batch expects.
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color(coverage[i], coverage[i], coverage[i], coverage[i]);

            Page page = Place(width + 2, height + 2, out int x, out int y);
            page.Image.SetData(0, new Rectangle(x + 1, y + 1, width, height), pixels, 0, pixels.Length);
            return new Letter(page, new Rectangle(x + 1, y + 1, width, height), x0, y0);
        }

        /// <summary>Finds room for a rectangle, starting a new image when the last is full.</summary>
        private Page Place(int width, int height, out int x, out int y)
        {
            Page? page = _pages.Count > 0 ? _pages[^1] : null;
            if (page is not null)
            {
                if (page.X + width > page.Size)
                {
                    page.X = 0;
                    page.Y += page.RowHeight;
                    page.RowHeight = 0;
                }

                if (page.Y + height > page.Size || width > page.Size)
                    page = null;
            }

            if (page is null)
            {
                int wanted = (int)System.Numerics.BitOperations.RoundUpToPowerOf2((uint)(8 * Pixels));
                page = new Page(_font._device, Math.Max(Math.Clamp(wanted, MinPageSize, MaxPageSize), Math.Max(width, height)));
                _pages.Add(page);
            }

            x = page.X;
            y = page.Y;
            page.X += width;
            page.RowHeight = Math.Max(page.RowHeight, height);
            return page;
        }

        public void Dispose()
        {
            foreach (Page page in _pages)
                page.Dispose();
            _pages.Clear();
        }
    }
}
