namespace OSK.Petra.Achievements.Models;

/// <summary>
/// Whether players should see an achievement before they complete it.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Sessions still list secret achievements, so the game's UI has to hide them.</item>
/// </list>
/// </remarks>
public enum AchievementVisibility
{
    /// <summary>
    /// Shown to players.
    /// </summary>
    Visible,

    /// <summary>
    /// Hidden until it's completed. Milestones aren't raised for it.
    /// </summary>
    Secret
}
