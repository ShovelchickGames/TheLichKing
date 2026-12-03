// 261203_code
// 261203_documentation

using TheLichKing.Data;
using TheLichKing.Rules;

namespace TheLichKing.Scenes;

/// <summary>
/// Notices when a side's life changes and says how the change shows: the amount beside the life band, fading in,
/// staying and fading out, and the band flashing once for each point.
/// </summary>
/// <param name="style">How a change shows.</param>
internal sealed class LifeChangeTracker(LifeChangeStyle style)
{
    private readonly Dictionary<Side, int> _lastLife = [];
    private readonly Dictionary<Side, (int Change, float Start)> _changes = [];

    /// <summary>Forgets any change showing, and takes each side's life as it is now as the starting point.</summary>
    /// <param name="life">The life of a side; below zero counts as zero.</param>
    public void Reset(Func<Side, int> life)
    {
        _changes.Clear();
        foreach (Side side in new[] { Side.Player, Side.Opponent })
            _lastLife[side] = Math.Max(0, life(side));
    }

    /// <summary>Starts showing the change in any side whose life is not what it was.</summary>
    /// <param name="life">The life of a side; below zero counts as zero.</param>
    /// <param name="clock">Seconds since the board opened.</param>
    public void Note(Func<Side, int> life, float clock)
    {
        foreach (Side side in new[] { Side.Player, Side.Opponent })
        {
            int now = Math.Max(0, life(side));
            if (_lastLife.TryGetValue(side, out int before) && now != before)
                _changes[side] = (now - before, clock);
            _lastLife[side] = now;
        }
    }

    /// <summary>Says whether a life band is lit by a flash now, and how strong the amount beside it is.</summary>
    /// <param name="side">The side whose life changed.</param>
    /// <param name="clock">Seconds since the board opened.</param>
    /// <returns>The change, whether the band is flashing, and the amount's opacity; null if nothing is showing.</returns>
    public (int Change, bool Flashing, float Opacity)? Now(Side side, float clock)
    {
        if (!_changes.TryGetValue(side, out (int Change, float Start) shown))
            return null;

        float age = clock - shown.Start;
        float total = style.FadeInSeconds + style.HoldSeconds + style.FadeOutSeconds;
        if (age >= total)
        {
            _changes.Remove(side);
            return null;
        }

        float opacity = age < style.FadeInSeconds ? age / Math.Max(style.FadeInSeconds, 0.001f)
            : age < style.FadeInSeconds + style.HoldSeconds ? 1f
            : (total - age) / Math.Max(style.FadeOutSeconds, 0.001f);
        // One flash for each point, sped up for a big change so that they all fit, down to the shortest allowed.
        int count = Math.Abs(shown.Change);
        float each = Math.Clamp(style.MaxFlashSeconds / count, style.MinFlashSeconds, style.FlashSeconds);
        int flashes = Math.Min(count, (int)MathF.Floor(style.MaxFlashSeconds / each + 0.001f));
        bool flashing = age < flashes * each && age % each < each / 2;
        return (shown.Change, flashing, opacity);
    }
}
