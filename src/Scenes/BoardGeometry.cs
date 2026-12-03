// 261203_code
// 261203_documentation

using Microsoft.Xna.Framework;
using TheLichKing.Data;

namespace TheLichKing.Scenes;

/// <summary>
/// The arithmetic of the board's layout that needs nothing but numbers: how the design-sized board sits in a window,
/// and how the player's hand is sized, fanned and spread. Sizes are design pixels unless said.
/// </summary>
internal static class BoardGeometry
{
    /// <summary>Works out how the design-sized board sits in a window: as large as fits without stretching, centred.</summary>
    /// <param name="viewWidth">The window's drawing width in pixels.</param>
    /// <param name="viewHeight">The window's drawing height in pixels.</param>
    /// <param name="designWidth">The board's design width.</param>
    /// <param name="designHeight">The board's design height.</param>
    /// <returns>Window pixels per design pixel, and where the board's top left corner goes.</returns>
    public static (float Scale, Vector2 Offset) Fit(int viewWidth, int viewHeight, int designWidth, int designHeight)
    {
        float scale = Math.Min((float)viewWidth / designWidth, (float)viewHeight / designHeight);
        return (scale, new Vector2((viewWidth - designWidth * scale) / 2, (viewHeight - designHeight * scale) / 2));
    }

    /// <summary>Converts a window position to design pixels.</summary>
    /// <param name="window">A position in the window.</param>
    /// <param name="scale">Window pixels per design pixel.</param>
    /// <param name="offset">Where the board's top left corner is in the window.</param>
    /// <returns>The same position on the design-sized board.</returns>
    public static Point ToDesign(Point window, float scale, Vector2 offset) =>
        ((window.ToVector2() - offset) / scale).ToPoint();

    /// <summary>How wide a row of slots is.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="slots">The number of slots.</param>
    public static int SlotsRowWidth(BoardLayout layout, int slots) =>
        slots * layout.SlotWidth + (slots - 1) * layout.SlotGap;

    /// <summary>The width of a card in hand: that of <c>handFullCount</c> cards and the gaps between them filling the row of slots.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="slotsRowWidth">How wide the row of slots is.</param>
    public static int HandCardWidth(BoardLayout layout, int slotsRowWidth) => (int)MathF.Round(
        (slotsRowWidth - (layout.HandFullCount - 1) * layout.HandGap) / (float)layout.HandFullCount);

    /// <summary>The height of a card in hand, in the proportions of a slot.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="cardWidth">The width of a card in hand.</param>
    public static int HandCardHeight(BoardLayout layout, int cardWidth) =>
        (int)MathF.Round(cardWidth * (float)layout.SlotHeight / layout.SlotWidth);

    /// <summary>How a card in hand is turned and lowered at rest, so the hand makes a fan.</summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="index">The card's position in the hand.</param>
    /// <param name="count">The number of cards in the hand.</param>
    /// <returns>The turn in radians, clockwise, and the drop in design pixels.</returns>
    public static (float Angle, float Drop) Fan(BoardLayout layout, int index, int count)
    {
        float step = index - (count - 1) / 2f;
        return (MathHelper.ToRadians(step * layout.HandFanDegrees), step * step * layout.HandFanDrop);
    }

    /// <summary>
    /// The distance from one card's left edge to the next's: cards overlap as far as the part the hand is sorted by stays
    /// visible, but never less than the least spread, and the row never grows past the slots.
    /// </summary>
    /// <param name="layout">The board's layout.</param>
    /// <param name="cardWidth">The width of a card in hand.</param>
    /// <param name="visibleWidth">How much of each card must show for the sort to be seen.</param>
    /// <param name="count">The number of cards in the hand.</param>
    /// <param name="slotsRowWidth">How wide the row of slots is.</param>
    public static float HandStep(BoardLayout layout, int cardWidth, float visibleWidth, int count, int slotsRowWidth)
    {
        float full = cardWidth + layout.HandGap;
        float step = Math.Clamp(visibleWidth, full * layout.HandMinSpreadFraction, full);
        return count > 1 ? Math.Min(step, (slotsRowWidth - cardWidth) / (float)(count - 1)) : step;
    }

    /// <summary>The left edge of a card in a row that is centred on a point.</summary>
    /// <param name="middle">The point the row is centred on.</param>
    /// <param name="cardWidth">The width of a card.</param>
    /// <param name="step">The distance between neighbouring cards' left edges.</param>
    /// <param name="index">The card's position in the row.</param>
    /// <param name="count">The number of cards in the row.</param>
    public static int RowLeft(float middle, int cardWidth, float step, int index, int count) =>
        (int)(middle - (cardWidth + step * (count - 1)) / 2 + index * step);
}
