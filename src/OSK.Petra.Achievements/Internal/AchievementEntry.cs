using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Internal;

internal class AchievementEntry(IAchievement achievement, AchievementProgressionState savedState)
{
    public IAchievement Achievement => achievement;

    /// <summary>
    /// What the repository has.
    /// </summary>
    public AchievementProgressionState Saved { get; set; } = savedState;

    /// <summary>
    /// What the player sees. This is ahead of <see cref="Saved"/> when there is progress that only counts at the end of the session.
    /// </summary>
    public AchievementProgressionState Current { get; set; } = savedState;
}
