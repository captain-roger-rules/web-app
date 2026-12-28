namespace CaptainRoger.Training;

public sealed record TrainingAttempt(
    string Id, string RuleId, string TargetId, DateTimeOffset Date,
    string Mode, int Score, bool Assisted, string Text, int Version = 1);

public readonly record struct LearningProgress(int Streak, int Required, bool Learned)
{
    public string Counter => $"{Streak}/{Required} correct answers";

    public LearningProgress Apply(TrainingAttempt attempt) => attempt.Mode switch
    {
        "auto-learn" => new(0, Required, true),
        "unlearned" => new(0, Required, false),
        "learn" when !Learned && attempt.Score == 100 => new(Streak + 1, Required, Streak + 1 == Required),
        "learn" when !Learned => new(0, Required, false),
        _ => this
    };
}

public static class LegacyHistory
{
    // Match old branch answers to the catalogue's numbered lines. A missing
    // line provides no evidence about the child. Keep the original in storage.
    public static IEnumerable<TrainingAttempt> Passages(Rule branch, TrainingAttempt attempt)
    {
        var lines = attempt.Text.ReplaceLineEndings("\n").Split('\n');
        var reference = branch.FullText().Split('\n');
        // Historical answers used the original numbered lines, even for grouped lists.
        var items = branch.DescendantsAndSelf().Where(item => item.Text.Length > 0).ToArray();
        if (reference.Length != items.Length) yield break;
        var markers = items.Select((item, index) => reference[index][..^item.Text.Length]).ToArray();
        var complete = lines.Length == items.Length && markers.Select((prefix, index) =>
            lines[index].StartsWith(prefix, StringComparison.Ordinal)).All(matches => matches);

        for (var i = 0; i < items.Length; i++)
        {
            var item = items[i];
            var marker = markers[i];
            string answer;
            if (complete || marker.Length == 0)
            {
                answer = lines[i][marker.Length..];
            }
            else
            {
                if (markers.Count(prefix => prefix == marker) != 1) continue;
                var matches = lines.Where(line => line.StartsWith(marker, StringComparison.Ordinal)).ToArray();
                if (matches.Length != 1) continue;
                answer = matches[0][marker.Length..];
            }
            if (string.IsNullOrWhiteSpace(answer)) continue;
            var score = RecallMarking.Check(answer, item.Text, false).Score;
            yield return attempt with { TargetId = item.Id, Text = answer, Score = score };
        }
    }
}

public sealed record Mastery(string Colour, string Label)
{
    private static readonly Mastery Black = new("black", "Untested");
    private static readonly Mastery Red = new("red", "Needs work");
    private static readonly Mastery Amber = new("amber", "Needs review");
    private static readonly Mastery Yellow = new("yellow", "Passed");
    private static readonly Mastery Green = new("green", "Fresh pass");

    public static Mastery Of(TrainingAttempt? latest)
    {
        if (latest is null)
        {
            return Black;
        }
        if (latest.Score < 70)
        {
            return Red;
        }

        var age = DateTimeOffset.UtcNow - latest.Date;
        if (latest.Score < 100 || age.TotalDays >= 30)
        {
            return Amber;
        }

        return latest.Assisted || age.TotalDays >= 14 ? Yellow : Green;
    }
}
