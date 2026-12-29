using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public class AchievementProgessUpdatedEvent(IAchievement achievement): AchievementSystemEvent(achievement)
{
}
