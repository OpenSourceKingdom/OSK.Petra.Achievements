using System;
using System.Collections.Generic;

namespace OSK.Petra.Achievements.Models;

public interface IAchievement
{
    Guid Id { get; }

    Dictionary<AchievementPlatformName, string> ExternalIds { get; }

    AchievementVisibility Visibility { get; }

    string Category { get; }

    string Name { get; }

    int Points { get; }

    /// <summary>
    /// How often progress is signalled with an <see cref="Events.AchievementMilestoneReachedEvent"/>. This is ignored for secret achievements.
    /// </summary>
    AchievementMilestoneInterval MilestoneInterval { get; }

    AchievementSessionPolicy? SessionPolicy { get; }

    ICollection<Guid> PrerequisiteAchievementIds { get; }

    ICollection<IAchievementRequirement> Requirements { get; }
}
