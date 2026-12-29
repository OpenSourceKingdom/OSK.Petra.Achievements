using OSK.Messages.Abstractions;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Something that happened in the game that can count towards achievements, such as defeating an enemy.
/// </summary>
public interface IAchievementProgressEvent : IMessage
{
}
