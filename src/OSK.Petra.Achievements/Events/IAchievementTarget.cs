using System;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Something in the game that achievements can ask for, such as a type of enemy.
/// </summary>
public interface IAchievementTarget
{
    /// <summary>
    /// Identifies the kind of target, and not one instance of it.
    /// </summary>
    Guid Id { get; }

    /// <summary>
    /// Groups the target belongs to, such as "boss" or "flying".
    /// </summary>
    string[] AchievementTags { get; }
}
