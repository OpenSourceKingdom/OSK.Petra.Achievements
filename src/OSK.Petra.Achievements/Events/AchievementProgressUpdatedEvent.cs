using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Raised each time a player's progress towards an achievement changes.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>The progress can still be lost if it depends on how the session ends. Use <see cref="AchievementMilestoneReachedEvent"/> to announce progress to the player.</item>
/// </list>
/// </remarks>
public class AchievementProgressUpdatedEvent(AchievementStatePair statePair): AchievementSystemEvent(statePair)
{
}
