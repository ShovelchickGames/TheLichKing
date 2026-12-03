// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheLichKing.Data;

namespace TheLichKing;

/// <summary>
/// Paints a set's icon in a rarity's colours: the icon's shape filled with the rarity's colour (shaded from top to
/// bottom if it has a gradient), a thin outline just inside the shape's edge, and a glow around it if the rarity has
/// one. It works on pixels alone, so it needs no graphics device.
/// </summary>
internal static class RarityIcon
{
    /// <summary>
    /// How many pixels of room the picture of an icon has on every side, for the glow to spread into. It is the same
    /// for every rarity, so that every icon sits in the same place.
    /// </summary>
    /// <param name="size">The icon's width and height in pixels.</param>
    /// <param name="rarities">The rarity settings giving the glow's radius.</param>
    /// <returns>The padding in pixels.</returns>
    public static int Padding(int size, RaritySettings rarities) => (int)MathF.Ceiling(rarities.GlowRadius * size);

    /// <summary>Paints a square icon in a rarity's style.</summary>
    /// <param name="source">The icon's pixels, premultiplied, row by row. Only its transparency, the icon's shape, is used.</param>
    /// <param name="size">The icon's width and height in pixels.</param>
    /// <param name="rarities">The rarity settings giving the outline's width and the glow's radius.</param>
    /// <param name="style">The rarity.</param>
    /// <returns>The pixels of the painted icon, premultiplied, on a square with <see cref="Padding"/> around the icon.</returns>
    public static Color[] Paint(Color[] source, int size, RaritySettings rarities, RarityStyle style)
    {
        int pad = Padding(size, rarities);
        int canvas = size + 2 * pad;
        float outlineWidth = rarities.OutlineWidth * size;
        float glowRadius = rarities.GlowRadius * size;

        // The shape: how much of each pixel the icon covers, 0 to 1, in a canvas with room around it.
        var coverage = new float[canvas * canvas];
        int top = size, bottom = 0;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float alpha = source[y * size + x].A / 255f;
                coverage[(y + pad) * canvas + x + pad] = alpha;
                if (alpha >= 0.5f)
                {
                    top = Math.Min(top, y);
                    bottom = Math.Max(bottom, y);
                }
            }
        }

        Vector3 fillTop = Vector3.Lerp(style.Color.ToVector3(), Vector3.One, style.Gradient);
        Vector3 fillBottom = Vector3.Lerp(style.Color.ToVector3(), Vector3.Zero, style.Gradient);
        var painted = new Color[canvas * canvas];
        for (int y = 0; y < canvas; y++)
        {
            for (int x = 0; x < canvas; x++)
            {
                float alpha = coverage[y * canvas + x];
                Vector3 color = Vector3.Zero;
                float glow = 0;
                if (alpha > 0)
                {
                    float t = bottom > top ? Math.Clamp((y - pad - top) / (float)(bottom - top), 0, 1) : 0;
                    color = Vector3.Lerp(fillTop, fillBottom, t);
                    if (style.Outline is { } outline && outlineWidth > 0)
                    {
                        // Within the outline's width of the edge, the colour is the outline's.
                        float edge = DistanceTo(coverage, canvas, x, y, outlineWidth + 1, outside: true);
                        float amount = Math.Clamp(outlineWidth - edge + 1, 0, 1);
                        color = Vector3.Lerp(color, outline.ToVector3(), amount);
                    }
                }

                if (alpha < 1 && style.Glow is not null && glowRadius > 0)
                {
                    float away = DistanceTo(coverage, canvas, x, y, glowRadius, outside: false);
                    float near = Math.Clamp(1 - away / glowRadius, 0, 1);
                    glow = near * near * 0.6f;
                }

                // The glow sits under the shape: the shape, then the glow where the shape is not.
                Vector3 glowColor = style.Glow?.ToVector3() ?? Vector3.Zero;
                Vector3 mixed = color * alpha + glowColor * glow * (1 - alpha);
                float total = alpha + glow * (1 - alpha);
                painted[y * canvas + x] = new Color(mixed.X, mixed.Y, mixed.Z, total);
            }
        }

        return painted;
    }

    // The distance from a pixel to the nearest pixel that is outside the shape (for one inside it), or to the nearest
    // pixel inside it (for one outside), looking no further than a limit; past the limit, the limit.
    private static float DistanceTo(float[] coverage, int canvas, int x, int y, float limit, bool outside)
    {
        int reach = (int)MathF.Ceiling(limit);
        float best = limit;
        for (int dy = -reach; dy <= reach; dy++)
        {
            for (int dx = -reach; dx <= reach; dx++)
            {
                int nx = x + dx;
                int ny = y + dy;
                bool covered = nx >= 0 && ny >= 0 && nx < canvas && ny < canvas && coverage[ny * canvas + nx] >= 0.5f;
                if (covered == outside)
                    continue;

                best = Math.Min(best, MathF.Sqrt(dx * dx + dy * dy));
            }
        }

        return best;
    }
}
