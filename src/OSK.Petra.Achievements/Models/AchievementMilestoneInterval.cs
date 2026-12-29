namespace OSK.Petra.Achievements.Models;

/// <summary>
/// How often a player is told about their progress towards an achievement. The values are percentages.
/// </summary>
public enum AchievementMilestoneInterval
{
    /// <summary>
    /// Milestones aren't raised.
    /// </summary>
    None = 0,

    /// <summary>
    /// At 10%, 20%, and so on up to 90%.
    /// </summary>
    TenPercent = 10,

    /// <summary>
    /// At 25%, 50% and 75%.
    /// </summary>
    TwentyFivePercent = 25,

    /// <summary>
    /// Only at 50%.
    /// </summary>
    FiftyPercent = 50
}
