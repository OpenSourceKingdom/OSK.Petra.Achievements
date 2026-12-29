namespace OSK.Petra.Achievements.Models;

/// <summary>
/// An achievement with a player's progress towards it.
/// </summary>
public record AchievementStatePair
{
    public required IAchievement Achievement { get; init; }

    public required AchievementProgressionState ProgressionState { get; init; }
}
