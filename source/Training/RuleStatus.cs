namespace CaptainRoger.Training;

public sealed record RuleStatus(Mastery Mastery, int Tested, int Available, DateTimeOffset? LastTested, bool Learned);
