// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TheLichKing.Data;
using TheLichKing.Rules;

namespace TheLichKing.Scenes;

/// <summary>Which creatures show a sleep icon, and how far each has faded in: in while asleep, out once the turn has ended.</summary>
/// <param name="style">How the icon fades.</param>
internal sealed class SleepFades(SleepStyle style)
{
    private readonly Dictionary<(Side Side, int Slot), (float Level, float Age)> _sleepers = [];

    /// <summary>The icons showing, with how far each has faded in (0 to 1) and how long it has shown, in seconds.</summary>
    public IEnumerable<(Side Side, int Slot, float Level, float Age)> Showing =>
        _sleepers.Select(pair => (pair.Key.Side, pair.Key.Slot, pair.Value.Level, pair.Value.Age));

    /// <summary>Forgets every icon.</summary>
    public void Clear() => _sleepers.Clear();

    /// <summary>Fades each icon in while its creature is asleep, and out otherwise; an icon goes at once with its creature.</summary>
    /// <param name="match">The game.</param>
    /// <param name="seconds">Time since the previous update.</param>
    public void Advance(Match match, float seconds)
    {
        foreach (Side side in new[] { Side.Opponent, Side.Player })
        {
            for (int slot = 0; slot < match.Rules.BoardSlots; slot++)
            {
                (float level, float age) = _sleepers.GetValueOrDefault((side, slot));
                bool asleep = match.IsAsleep(side, slot);
                level = Math.Clamp(
                    level + (asleep ? seconds / style.FadeInSeconds : -seconds / style.FadeOutSeconds), 0, 1);

                if (level > 0 && match[side].CardAt(slot) is not null)
                    _sleepers[(side, slot)] = (level, age + seconds);
                else
                    _sleepers.Remove((side, slot));
            }
        }
    }
}

/// <summary>Draws the looping sleep animation over each sleeping creature.</summary>
/// <param name="device">The graphics device.</param>
/// <param name="data">The loader for the AppData files.</param>
/// <param name="sprites">The sprite batch the board draws with.</param>
/// <param name="style">How the animation looks.</param>
internal sealed class SleepIcons(GraphicsDevice device, GameData data, SpriteBatch sprites, SleepStyle style)
{
    /// <summary>Which creatures are asleep, and how far their icons have faded in.</summary>
    public SleepFades Fades { get; } = new(style);

    /// <summary>Draws the sleep animation in the middle of each creature that has one showing.</summary>
    /// <param name="middle">Where the middle of a slot is, in design pixels.</param>
    public void Draw(Func<Side, int, Vector2> middle)
    {
        foreach ((Side side, int slot, float level, float age) in Fades.Showing)
            DrawOne(middle(side, slot), age, level);
    }

    /// <summary>Draws one frame of the sleep animation.</summary>
    /// <param name="middle">The middle of the sleeping card.</param>
    /// <param name="age">How long the icon has been showing, in seconds.</param>
    /// <param name="level">How far it has faded in, from 0 to 1.</param>
    private void DrawOne(Vector2 middle, float age, float level)
    {
        SleepStyle sleep = style;
        float loop = age / sleep.CycleSeconds % 1;
        float opacity = sleep.OpacityFraction * level;
        foreach (SleepPiece piece in sleep.Pieces)
        {
            float size = 1;
            if (piece.AppearFraction is { } appear)
            {
                if (loop < appear)
                    continue;

                // Grows past its size and settles back.
                float grown = Math.Min(1, (loop - appear) / sleep.PopFraction);
                size = grown + sleep.PopOvershootFraction * MathF.Sin(grown * MathF.PI);
            }

            Texture2D image = data.LoadTexture(device, piece.Image);
            float lift = piece.Bob * MathF.Sin((loop + piece.PhaseFraction) * MathHelper.TwoPi);
            sprites.Draw(image, middle + new Vector2(piece.X, piece.Y + lift) * sleep.Scale, null, Color.White * opacity,
                MathHelper.ToRadians(piece.TiltDegrees), new Vector2(image.Width / 2f, image.Height / 2f),
                piece.Width / image.Width * size * sleep.Scale, SpriteEffects.None, 0);
        }
    }
}
