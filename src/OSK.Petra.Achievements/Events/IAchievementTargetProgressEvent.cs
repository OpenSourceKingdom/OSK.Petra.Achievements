namespace OSK.Petra.Achievements.Events;

/// <summary>
/// A progress event that happened to something, so that an achievement can only count certain targets.
/// </summary>
public interface IAchievementTargetProgressEvent: IAchievementProgressEvent
{
    /// <summary>
    /// What the event happened to.
    /// </summary>
    IAchievementTarget Target { get; }
}
