namespace OSK.Petra.Achievements.Events;

public interface IAchievementTargetProgressEvent: IAchievementProgressEvent
{
    IAchievementTarget Target { get; }
}
