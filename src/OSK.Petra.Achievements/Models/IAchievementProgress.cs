using System;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// The progress towards a requirement.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Implementations should be immutable and compare by value, because changes are found by comparing the old and new progress.</item>
/// </list>
/// </remarks>
public interface IAchievementProgress
{
    /// <summary>
    /// The requirement that the progress is for.
    /// </summary>
    Guid RequirementId { get; }

    /// <summary>
    /// Whether the requirement is met.
    /// </summary>
    bool IsComplete { get; }

    /// <summary>
    /// Gets the progress from 0 to 1, rounded down so it's only 1 when it's complete.
    /// </summary>
    float GetProgress(int decimals = 2);
}
