namespace OSK.Petra.Achievements.Models;

public class AchievementStatePair
{
    public IAchievement Achievement { get; set; }

    public AchievementProgressionState ProgressionState { get; set; }
}
