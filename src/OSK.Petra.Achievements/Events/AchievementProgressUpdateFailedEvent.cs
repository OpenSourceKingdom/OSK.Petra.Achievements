using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public class AchievementProgressUpdateFailedEvent(IAchievement achievement, Output output): AchievementSystemEvent(achievement)
{
    public Output Output => output;
}
