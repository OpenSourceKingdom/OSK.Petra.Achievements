namespace OSK.Petra.Achievements.Models;

/// <summary>
/// What happens to progress that hasn't completed the achievement when a session ends.
/// </summary>
public enum AchievementSessionPersistenceMode
{
    /// <summary>
    /// It's saved, if it counts for how the session ended.
    /// </summary>
    Always,

    /// <summary>
    /// It's lost, so the achievement has to be completed in a single session.
    /// </summary>
    PerSession
}
