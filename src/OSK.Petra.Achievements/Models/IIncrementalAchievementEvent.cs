using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// A progress event that counts as one step, such as a single kill.
/// </summary>
public interface IIncrementalAchievementEvent : IAchievementTargetProgressEvent
{
}
