// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;

namespace TheLichKing;

/// <summary>The sizes a play window may have, which always keep the board's width-to-height ratio.</summary>
internal static class WindowShape
{
    /// <summary>The largest window of a ratio that fits in an area, such as the desktop less the task bar.</summary>
    /// <param name="areaWidth">The area's width in pixels.</param>
    /// <param name="areaHeight">The area's height in pixels.</param>
    /// <param name="ratio">The window's width divided by its height.</param>
    /// <returns>The window's width and height in pixels.</returns>
    public static Point LargestFit(int areaWidth, int areaHeight, double ratio)
    {
        int width = (int)Math.Min(areaWidth, Math.Floor(Math.Min(areaHeight, (double)int.MaxValue / 2) * ratio));
        return new Point(width, (int)Math.Round(width / ratio));
    }
}
