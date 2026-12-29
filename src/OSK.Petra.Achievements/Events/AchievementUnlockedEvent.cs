using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Raised when a player completes the prerequisites of an achievement, so its progress starts counting.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>This isn't raised for completing an achievement. That's <see cref="AchievementCompletedEvent"/>.</item>
/// </list>
/// </remarks>
public class AchievementUnlockedEvent(AchievementStatePair statePair) : AchievementSystemEvent(statePair)
{
}
