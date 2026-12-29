namespace OSK.Petra.Achievements.Models;

public class AchievementSessionPolicy
{
    public AchievementSessionCompletionBehavior CompletionBehavior { get; set; }

    public AchievementSessionPersistenceMode PersistenceMode { get; set; }
}
