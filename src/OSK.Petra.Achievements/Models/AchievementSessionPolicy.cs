namespace OSK.Petra.Achievements.Models;

/// <summary>
/// Decides when progress counts, and whether it's kept between sessions.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>By default, progress counts immediately and is always kept. An achievement without a policy does the same.</item>
/// </list>
/// </remarks>
public class AchievementSessionPolicy
{
    /// <summary>
    /// When progress counts.
    /// </summary>
    public AchievementSessionCompletionBehavior CompletionBehavior { get; set; }

    /// <summary>
    /// What happens to partial progress when a session ends.
    /// </summary>
    public AchievementSessionPersistenceMode PersistenceMode { get; set; }
}
