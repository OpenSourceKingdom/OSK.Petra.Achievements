using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Raised when progress reaches a multiple of the achievement's <see cref="IAchievementDefinition.MilestoneInterval"/>.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>This is only raised for progress that's kept. If progress only counts at the end of a session, it's raised then, and not at all if the progress is lost.</item>
/// <item>If several milestones are passed at once, only the highest is raised.</item>
/// <item>Completing the achievement isn't a milestone, because it has <see cref="AchievementCompletedEvent"/>.</item>
/// </list>
/// </remarks>
public class AchievementMilestoneReachedEvent(AchievementStatePair statePair, int percentage): AchievementSystemEvent(statePair)
{
    /// <summary>
    /// The milestone, such as 50. The actual progress can be higher.
    /// </summary>
    public int Percentage => percentage;
}
