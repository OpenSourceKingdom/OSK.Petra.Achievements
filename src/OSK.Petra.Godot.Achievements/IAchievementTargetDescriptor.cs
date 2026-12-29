using System;

namespace OSK.Petra.Godot.Achievements;

/// <summary>
/// A resource that can be picked as a target in a <see cref="Data.Achievements.StandardTargetMatcher"/>, such as an enemy's configuration.
/// </summary>
public interface IAchievementTargetDescriptor
{
    /// <summary>
    /// The same id as <see cref="OSK.Petra.Achievements.Events.IAchievementTarget.Id"/> on the events for this target.
    /// </summary>
    Guid Id { get; }
}
