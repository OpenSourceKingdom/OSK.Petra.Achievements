namespace OSK.Petra.Achievements.Models;

/// <summary>
/// How an achievement session ended.
/// </summary>
public enum AchievementSessionResult
{
    /// <summary>
    /// The player reached the goal, such as by winning a match.
    /// </summary>
    Succeeded,

    /// <summary>
    /// The player played to the end without reaching the goal, such as by losing a match.
    /// </summary>
    Failed,

    /// <summary>
    /// The player left before the end, such as by quitting or being kicked.
    /// </summary>
    Abandoned
}
