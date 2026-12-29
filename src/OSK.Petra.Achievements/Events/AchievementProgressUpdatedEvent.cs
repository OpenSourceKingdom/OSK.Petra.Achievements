using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public class AchievementProgressUpdatedEvent(AchievementStatePair statePair): AchievementSystemEvent(statePair)
{
}
