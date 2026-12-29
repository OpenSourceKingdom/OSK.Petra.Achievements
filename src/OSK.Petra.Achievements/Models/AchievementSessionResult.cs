namespace OSK.Petra.Achievements.Models;

/// <summary>
/// How an achievement session ended.
/// </summary>
public enum AchievementSessionResult
{
    Succeeded,
    Failed,

    /// <summary>
    /// The player left before the end, such as by quitting or being kicked.
    /// </summary>
    Abandoned
}
