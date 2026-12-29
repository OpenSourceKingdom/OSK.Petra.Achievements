namespace OSK.Petra.Achievements.Models;

/// <summary>
/// An achievement with a player's progress towards it.
/// </summary>
public record AchievementStatePair
{
    /// <summary>
    /// The achievement as it's configured in the game.
    /// </summary>
    public required IAchievementDefinition Achievement { get; init; }

    /// <summary>
    /// The player's progress.
    /// </summary>
    public required AchievementProgressionState ProgressionState { get; init; }
}
