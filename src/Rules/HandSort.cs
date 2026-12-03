// 261203_code
// 261203_documentation

namespace TheLichKing.Rules;

/// <summary>How the player's hand is put in order: the keys a hand can be sorted by, and how cards compare by them.</summary>
internal static class HandSort
{
    /// <summary>The keys a hand can be sorted by; <c>handSortButton.order</c> in GameBoard.json lists some or all of them.</summary>
    public static readonly string[] Keys = ["Name", "Color", "Cost", "Type", "Attack", "Defense", "Rarity"];

    /// <summary>Compares two cards by one key. The rarer a card, the later it comes; a card with no rarity comes first.</summary>
    /// <param name="key">One of <see cref="Keys"/>.</param>
    /// <param name="first">One card.</param>
    /// <param name="second">The other card.</param>
    /// <param name="rarities">The rarities' names, from the most common to the rarest.</param>
    /// <returns>Negative, zero or positive, as for <see cref="IComparable{T}"/>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The key is not one of <see cref="Keys"/>.</exception>
    public static int Compare(string key, CardDefinition first, CardDefinition second, IReadOnlyList<string> rarities) => key switch
    {
        "Name" => string.Compare(first.Name, second.Name, StringComparison.OrdinalIgnoreCase),
        "Color" => first.Color is null ? (second.Color is null ? 0 : 1)
            : second.Color is null ? -1 : string.Compare(first.Color, second.Color, StringComparison.OrdinalIgnoreCase),
        "Cost" => first.Cost.CompareTo(second.Cost),
        "Type" => first.Type.CompareTo(second.Type),
        "Attack" => first.Attack.CompareTo(second.Attack),
        "Defense" => first.Defense.CompareTo(second.Defense),
        "Rarity" => Rank(first, rarities).CompareTo(Rank(second, rarities)),
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Not a key a hand can be sorted by."),
    };

    /// <summary>Lists the keys in the order they are applied when one leads: it first, then Name, then the others as listed.</summary>
    /// <param name="keys">The keys in the file's order.</param>
    /// <param name="first">The position in <paramref name="keys"/> of the key that leads.</param>
    /// <returns>The keys, leading one first, so that cards it does not tell apart are put in order by the rest.</returns>
    public static string[] Priority(string[] keys, int first) =>
        [keys[first], .. keys.Where((key, i) => i != first && key == "Name"),
            .. keys.Skip(first + 1).Concat(keys.Take(first)).Where(key => key != "Name")];

    /// <summary>Makes the comparison that puts a hand in order.</summary>
    /// <param name="priority">The keys, from <see cref="Priority"/>.</param>
    /// <param name="descending">True for the highest first.</param>
    /// <param name="rarities">The rarities' names, from the most common to the rarest.</param>
    /// <returns>A comparison of two cards.</returns>
    public static Comparison<CardDefinition> Order(string[] priority, bool descending, IReadOnlyList<string> rarities)
    {
        int direction = descending ? -1 : 1;
        return (first, second) =>
        {
            foreach (string key in priority)
            {
                int result = Compare(key, first, second, rarities);
                if (result != 0)
                    return result * direction;
            }

            return 0;
        };
    }

    /// <summary>How rare a card is: its place in the rarities, or -1 if it has no rarity.</summary>
    private static int Rank(CardDefinition card, IReadOnlyList<string> rarities) =>
        card.Rarity is { } rarity ? rarities.ToList().IndexOf(rarity) : -1;
}
