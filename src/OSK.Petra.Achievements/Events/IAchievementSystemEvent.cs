using OSK.Messages.Abstractions;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Something that happened to a player's achievements, raised by <see cref="Models.IAchievementSession.OnAchievementEvent"/>.
/// </summary>
public interface IAchievementSystemEvent: IMessage
{
}
