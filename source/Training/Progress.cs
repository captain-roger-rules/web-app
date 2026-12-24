namespace CaptainRoger.Training;

public sealed record TrainingAttempt(
    string Id, string RuleId, string TargetId, DateTimeOffset Date,
    string Mode, int Score, bool Assisted, string Text);

public readonly record struct LearningProgress(int Streak, int Required, bool Learned)
{
    public int Remaining => Learned ? 0 : Required - Streak;

    public static LearningProgress From(string ruleId, bool recall, IEnumerable<TrainingAttempt> attempts)
    {
        var required = recall ? 5 : 1;
        var streak = 0;
        var learned = false;
        foreach (var attempt in attempts.Where(attempt => attempt.RuleId == ruleId)
                     .OrderBy(attempt => attempt.Date).ThenBy(attempt => attempt.Id, StringComparer.Ordinal))
        {
            if (attempt.TargetId == ruleId && (attempt.Mode is "learned" or "unlearned"))
            {
                learned = attempt.Mode == "learned";
                streak = 0;
            }
            else if (!learned && attempt.Mode == "learn" && (!recall || attempt.TargetId == ruleId))
            {
                streak = attempt.Score == 100 ? streak + 1 : 0;
                learned = streak == required;
            }
        }
        return new(streak, required, learned);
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
