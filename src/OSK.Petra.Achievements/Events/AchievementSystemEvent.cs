using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public abstract class AchievementSystemEvent(AchievementStatePair statePair): IAchievementSystemEvent
{
    public IAchievement Achievement => statePair.Achievement;

    public AchievementProgressionState ProgressionState => statePair.ProgressionState;
}
