using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public class AchievementUnlockedEvent(IAchievement achievement) : AchievementSystemEvent(achievement)
{
}
