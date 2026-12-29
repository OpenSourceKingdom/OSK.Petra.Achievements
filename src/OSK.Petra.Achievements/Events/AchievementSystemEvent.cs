using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// The base for events that are raised by a session.
/// </summary>
public abstract class AchievementSystemEvent(AchievementStatePair statePair): IAchievementSystemEvent
{
    /// <summary>
    /// The achievement that the event is about.
    /// </summary>
    public IAchievement Achievement => statePair.Achievement;

    /// <summary>
    /// The player's state when the event was raised.
    /// </summary>
    public AchievementProgressionState ProgressionState => statePair.ProgressionState;
}
