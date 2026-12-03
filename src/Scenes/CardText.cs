// 261203_code
// 261203_documentation

using TheLichKing.Data;
using TheLichKing.Rules;

namespace TheLichKing.Scenes;

/// <summary>Replaces the {names} in a line of text with values.</summary>
internal static class Template
{
    /// <summary>Fills in a line of text.</summary>
    /// <param name="template">The line to fill in.</param>
    /// <param name="values">The names without braces, each with its value.</param>
    /// <returns>The filled line.</returns>
    public static string Fill(string template, params (string Name, object Value)[] values)
    {
        foreach ((string name, object value) in values)
            template = template.Replace($"{{{name}}}", $"{value}");
        return template;
    }
}

/// <summary>
/// The words on a card and how they are laid out: rules text wrapped round the frame's notch, names split over two
/// lines, long lines cut short. It needs only a way to measure text, so it does not depend on a graphics device.
/// </summary>
/// <param name="measure">The width of a line of text at a size, in the same units as the frame's.</param>
/// <param name="_words">The board's words.</param>
internal sealed class CardText(Func<string, float, float> measure, BoardText _words)
{
    private readonly Func<string, float, float> _measure = measure;

    /// <summary>
    /// Splits a card's name for the hand: as many whole words as fit in the first line's character limit (a first word
    /// longer than that still goes on it alone), and the rest on the second line.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="limit">The most characters, spaces included, on the first line.</param>
    /// <returns>One or two lines.</returns>
    public static List<string> SplitName(string name, int limit)
    {
        string[] words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string first = words.Length > 0 ? words[0] : "";
        int taken = Math.Min(words.Length, 1);
        while (taken < words.Length && first.Length + 1 + words[taken].Length <= limit)
            first += " " + words[taken++];

        List<string> lines = [first];
        if (taken < words.Length)
            lines.Add(string.Join(' ', words.Skip(taken)));

        return lines;
    }

    /// <summary>Cuts a line of text short, ending it with the board's ellipsis, if it is wider than the room.</summary>
    /// <param name="text">The text.</param>
    /// <param name="size">The text size, in frame units.</param>
    /// <param name="room">The room, in frame units.</param>
    /// <returns>The text, or its start and the ellipsis.</returns>
    public string Ellipsize(string text, float size, float room)
    {
        if (_measure(text, size) <= room)
            return text;

        while (text.Length > 0 && _measure(text + _words.Ellipsis, size) > room)
            text = text[..^1];

        return text.TrimEnd() + _words.Ellipsis;
    }

    /// <summary>
    /// Keeps the first lines of rules text that fit, and ends the last with the ellipsis if anything is left out or a line
    /// is too long for its room.
    /// </summary>
    /// <param name="lines">The wrapped lines.</param>
    /// <param name="rules">Where the text goes, which says how much room each line has.</param>
    /// <param name="most">The most lines to keep.</param>
    /// <returns>The lines to draw.</returns>
    public List<string> LimitRules(List<string> lines, FrameRules rules, int most)
    {
        List<string> kept = lines.Take(most).ToList();
        for (int i = 0; i < kept.Count; i++)
        {
            float baseline = rules.Y + i * rules.LineHeight;
            float room = baseline + rules.LineHeight * 0.3f > rules.CutoutTop
                ? rules.CutoutX - rules.CutoutGap - rules.X
                : rules.MaxWidth;
            bool last = i == kept.Count - 1;
            bool cut = last && lines.Count > most;
            string line = kept[i];
            if (!cut && _measure(line, rules.Size) <= room)
                continue;

            if (cut || _measure(line, rules.Size) > room)
            {
                string text = line;
                while (text.Length > 0 && _measure(text + _words.Ellipsis, rules.Size) > room)
                    text = text[..^1];

                kept[i] = text.TrimEnd() + _words.Ellipsis;
            }
        }

        return kept;
    }

    /// <summary>
    /// Breaks rules text into lines, keeping the lines that reach the frame's lower right notch short of it.
    /// </summary>
    /// <param name="text">The rules text.</param>
    /// <param name="rules">Where the text goes.</param>
    /// <returns>The lines, in frame units.</returns>
    public List<string> WrapRules(string text, FrameRules rules)
    {
        List<string> lines = [];
        string current = "";
        foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string tryLine = current.Length == 0 ? word : $"{current} {word}";
            float baseline = rules.Y + lines.Count * rules.LineHeight;
            // A line whose lower edge dips into the notch must end before it.
            float room = baseline + rules.LineHeight * 0.3f > rules.CutoutTop
                ? rules.CutoutX - rules.CutoutGap - rules.X
                : rules.MaxWidth;
            if (current.Length > 0 && _measure(tryLine, rules.Size) > room)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = tryLine;
            }
        }

        if (current.Length > 0)
            lines.Add(current);
        return lines;
    }

    /// <summary>
    /// Lays out rules text for a hovered or enlarged card: as large as the frame's large-text scale allows, but smaller
    /// (down to the usual size) if the text would then reach below the lowest line the frame allows.
    /// </summary>
    /// <param name="text">The rules text.</param>
    /// <param name="rules">Where the text goes at its usual size.</param>
    /// <param name="large">How much larger it may be, and the lowest line it may reach.</param>
    /// <returns>The text's place at the size chosen, and its lines.</returns>
    public (FrameRules Rules, List<string> Lines) FitLargeRules(string text, FrameRules rules, FrameLargeRules large)
    {
        for (float scale = large.Scale; scale > 1; scale -= 0.05f)
        {
            FrameRules bigger = rules with { Size = rules.Size * scale, LineHeight = rules.LineHeight * scale };
            List<string> lines = WrapRules(text, bigger);
            if (bigger.Y + (lines.Count - 1) * bigger.LineHeight <= large.LastBaseline)
                return (bigger, lines);
        }

        return (rules, WrapRules(text, rules));
    }

    /// <summary>Says what a spell does, in the words of the board.</summary>
    /// <param name="card">The spell.</param>
    /// <returns>One line of rules text.</returns>
    public string SpellSummary(CardDefinition card)
    {
        BoardText text = _words;
        return card.Damage > 0 ? Template.Fill(text.DamageSummary, ("damage", card.Damage))
            : card.DefenseBonus > 0 ? Template.Fill(text.BonusSummary, ("bonus", card.DefenseBonus))
            : card.Heal > 0 ? Template.Fill(text.HealSummary, ("heal", card.Heal))
            : card.Draw > 0 ? Template.Fill(text.DrawSummary, ("draw", card.Draw))
            : Template.Fill(text.ManaSummary, ("mana", card.Mana));
    }

    /// <summary>The words on a framed card's type line.</summary>
    /// <param name="card">The card.</param>
    /// <returns>Its type, and sub-type if it has one.</returns>
    public string KindText(CardDefinition card)
    {
        BoardText words = _words;
        return card.Type == CardType.Interrupt ? words.FrameInterrupt
            : card.Type == CardType.Ritual ? words.FrameRitual
            : card.Type == CardType.Charm ? words.FrameCharm
            : card.Type == CardType.Relic ? words.FrameRelic
            : card.Subtype is { } subtype ? Template.Fill(words.FrameSubtype, ("type", words.FrameCreature),
                ("subtype", words.SubtypeUppercase ? subtype.ToUpperInvariant() : subtype))
            : words.FrameCreature;
    }
}
