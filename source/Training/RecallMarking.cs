using System.Text.RegularExpressions;

namespace CaptainRoger.Training;

public sealed record MarkedText(string Text, bool Wrong = false);
public sealed record RecallResult(IReadOnlyList<MarkedText> Parts, int Score);

public static partial class RecallMarking
{
    [GeneratedRegex(@"[^\s]+|\n")]
    private static partial Regex TokenPattern();

    private static string NormaliseBreaks(string value) => value.ReplaceLineEndings("\n");

    private static string NormaliseQuotes(string value) =>
        value.Replace('‘', '\'').Replace('’', '\'').Replace('“', '"').Replace('”', '"');

    public static RecallResult Check(string written, string expected, bool live)
    {
        written = NormaliseBreaks(written);
        var answer = TokenPattern().Matches(written);
        var target = TokenPattern().Matches(NormaliseBreaks(expected));
        var actualText = answer.Select(token => NormaliseQuotes(token.Value)).ToArray();
        var expectedText = target.Select(token => NormaliseQuotes(token.Value)).ToArray();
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
        var row = answer.Count;
        var column = end;
        while (row > 0)
        {
            if (column > 0 && Matches(row, column) && costs[row, column] == costs[row - 1, column - 1])
            {
                row--;
                column--;
            }
            else if (column > 0 && costs[row, column] == costs[row, column - 1] + 1)
            {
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

        var parts = new List<MarkedText>();
        var index = 0;
        for (var i = 0; i < answer.Count; i++)
        {
            var token = answer[i];
            if (token.Index > index)
            {
                parts.Add(new(written[index..token.Index]));
            }
            parts.Add(new(token.Value, wrong[i]));
            index = token.Index + token.Length;
        }
        if (index < written.Length)
        {
            parts.Add(new(written[index..]));
        }

        var total = Math.Max(1, Math.Max(answer.Count, target.Count));
        var score = (int)Math.Floor(100d * (total - costs[answer.Count, end]) / total);
        return new(parts, score);
    }
}
