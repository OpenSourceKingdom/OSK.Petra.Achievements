using System;
using System.Collections.Generic;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// An achievement as it's configured in the game.
/// </summary>
public interface IAchievementDefinition
{
    /// <summary>
    /// Identifies the achievement in saved progress, so it can't change once the game is released.
    /// </summary>
    Guid Id { get; }

    /// <summary>
    /// The achievement's id on each platform. It's only tracked on platforms that it has an id for.
    /// </summary>
    Dictionary<AchievementPlatformName, string> ExternalIds { get; }

    /// <summary>
    /// Whether players should see the achievement before they complete it.
    /// </summary>
    AchievementVisibility Visibility { get; }

    /// <summary>
    /// Groups achievements in the game's UI.
    /// </summary>
    string Category { get; }

    /// <summary>
    /// The name that players see.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// How much the achievement is worth. The system doesn't use this itself.
    /// </summary>
    int Points { get; }

    /// <summary>
    /// How often progress is signalled with an <see cref="Events.AchievementMilestoneReachedEvent"/>. This is ignored for secret achievements.
    /// </summary>
    AchievementMilestoneInterval MilestoneInterval { get; }

    /// <summary>
    /// When progress counts and whether it's kept, or null to count it immediately and always keep it.
    /// </summary>
    AchievementSessionPolicy? SessionPolicy { get; }

    /// <summary>
    /// The achievements that have to be completed first. Progress doesn't count until they are.
    /// </summary>
    ICollection<Guid> PrerequisiteAchievementIds { get; }

    /// <summary>
    /// What the player has to do. The achievement is completed once every requirement is met.
    /// </summary>
    ICollection<IAchievementRequirement> Requirements { get; }
}
