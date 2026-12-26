using System.Text.RegularExpressions;

namespace CaptainRoger.Training;

public sealed record MarkedText(string Text, bool Wrong = false, bool Missing = false)
{
    public string? CssClass => Missing ? "missing-word" : Wrong ? "wrong" : null;
}
public sealed record RecallResult(IReadOnlyList<MarkedText> Parts, int Score);

public sealed class MarkingSettings
{
    public bool Capitalisation { get; set; } = true;
    public bool Punctuation { get; set; } = true;
    public bool AlternateSpellings { get; set; }
    public bool OxfordCommas { get; set; } = true;
}

public static partial class RecallMarking
{
    [GeneratedRegex(@"[^\s]+|\n")]
    private static partial Regex TokenPattern();

    private static string NormaliseBreaks(string value) => value.ReplaceLineEndings("\n");

    private static string NormaliseQuotes(string value) =>
        value.Replace('‘', '\'').Replace('’', '\'').Replace('“', '"').Replace('”', '"');

    [GeneratedRegex(@"[^\p{P}\s]+")]
    private static partial Regex WordPattern();

    private static readonly Dictionary<string, string> Spellings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["exonorate"] = "exonerate",
        ["maneuver"] = "manoeuvre", ["maneuvering"] = "manoeuvring",
        ["maneuverability"] = "manoeuvrability", ["draft"] = "draught",
        ["authorized"] = "authorised", ["organization"] = "organisation",
        ["signaling"] = "signalling", ["maneuvers"] = "manoeuvres",
        ["maneuvered"] = "manoeuvred", ["favoring"] = "favouring", ["harbors"] = "harbours",
        ["meters"] = "metres", ["meter"] = "metre", ["color"] = "colour",
        ["recognized"] = "recognised", ["recognizable"] = "recognisable",
        ["center"] = "centre", ["favor"] = "favour", ["defense"] = "defence"
    };

    private static string StandardSpelling(Match match)
    {
        var word = match.Value;
        if (!Spellings.TryGetValue(word, out var standard)) return word;
        if (word.All(char.IsUpper)) return standard.ToUpperInvariant();
        if (char.IsUpper(word[0])) return char.ToUpperInvariant(standard[0]) + standard[1..];
        return standard;
    }

    private static string[] Tokens(MatchCollection tokens, MarkingSettings settings)
    {
        var values = tokens.Select(token => NormaliseQuotes(token.Value)).ToArray();
        var earlierComma = false;
        for (var i = 0; i < values.Length; i++)
        {
            var value = values[i];
            // Only a list can have a serial comma. Keep commas joining clauses
            // and commas earlier in the list significant.
            if (settings.OxfordCommas && earlierComma && value.EndsWith(',') && i + 2 < values.Length &&
                values[i + 1].ToLowerInvariant() is "and" or "or" or "nor" && values[i + 2] != "\n")
            {
                value = value[..^1];
            }
            if (value.EndsWith(',')) earlierComma = true;
            if (value == "\n" || value.EndsWith('.') || value.EndsWith(';') || value.EndsWith(':'))
                earlierComma = false;
            if (!settings.Punctuation)
                value = string.Concat(value.Where(c => !char.IsPunctuation(c)));
            if (settings.AlternateSpellings) value = WordPattern().Replace(value, StandardSpelling);
            values[i] = settings.Capitalisation ? value : value.ToLowerInvariant();
        }
        return values;
    }

    public static RecallResult Check(string written, string expected, bool live, MarkingSettings? settings = null)
    {
        written = NormaliseBreaks(written);
        var answer = TokenPattern().Matches(written);
        var target = TokenPattern().Matches(NormaliseBreaks(expected));
        settings ??= new();
        var actualText = Tokens(answer, settings);
        var expectedText = Tokens(target, settings);
        var lastWordIsOpen = written.Length > 0 && !char.IsWhiteSpace(written[^1]);
        var costs = new ushort[answer.Count + 1, target.Count + 1];
        for (var i = 0; i <= answer.Count; i++)
        {
            costs[i, 0] = (ushort)i;
        }
        for (var j = 0; j <= target.Count; j++)
        {
            costs[0, j] = (ushort)j;
        }

        bool Matches(int i, int j)
        {
            return (live && lastWordIsOpen && i == answer.Count)
                ? expectedText[j - 1].StartsWith(actualText[i - 1], StringComparison.Ordinal)
                : actualText[i - 1] == expectedText[j - 1];
        }

        for (var i = 1; i <= answer.Count; i++)
        {
            for (var j = 1; j <= target.Count; j++)
            {
                var substitution = costs[i - 1, j - 1] + (Matches(i, j) ? 0 : 1);
                costs[i, j] = (ushort)Math.Min(substitution, 1 + Math.Min(costs[i - 1, j], costs[i, j - 1]));
            }
        }

        var end = target.Count;
        if (live)
        {
            // An unwritten suffix of the expected text is still in progress.
            for (var j = target.Count - 1; j >= 0; j--)
            {
                if (costs[answer.Count, j] < costs[answer.Count, end])
                {
                    end = j;
                }
            }
        }

        var wrong = new bool[answer.Count];
        // Each gap can represent one or more skipped words, including either end.
        var missing = new bool[answer.Count + 1];
        var row = answer.Count;
        var column = end;
        while (row > 0)
        {
            // On a tie keep the earlier match, e.g. "of these" for "of any of these".
            if (column > 0 && costs[row, column] == costs[row, column - 1] + 1)
            {
                missing[row] = true;
                column--;
            }
            else if (column > 0 && Matches(row, column) && costs[row, column] == costs[row - 1, column - 1])
            {
                row--;
                column--;
            }
            else if (costs[row, column] == costs[row - 1, column] + 1)
            {
                wrong[--row] = true;
            }
            else
            {
                wrong[--row] = true;
                column--;
            }
        }

        missing[0] = column > 0;
        var parts = new List<MarkedText>();
        var index = 0;
        for (var i = 0; i < answer.Count; i++)
        {
            var token = answer[i];
            if (token.Index > index || missing[i])
            {
                parts.Add(new(written[index..token.Index], Missing: missing[i]));
            }
            parts.Add(new(token.Value, wrong[i]));
            index = token.Index + token.Length;
        }
        if (index < written.Length || missing[answer.Count])
        {
            parts.Add(new(written[index..], Missing: missing[answer.Count]));
        }

        var total = Math.Max(1, Math.Max(answer.Count, target.Count));
        var score = (int)Math.Floor(100d * (total - costs[answer.Count, end]) / total);
        return new(parts, score);
    }
}
