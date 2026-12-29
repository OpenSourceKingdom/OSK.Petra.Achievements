using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public abstract class AchievementSystemEvent(IAchievement achievement): IAchievementSystemEvent
{
    public IAchievement Achievement => achievement;
}
