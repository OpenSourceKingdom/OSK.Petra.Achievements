using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Achievements.Internal;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// A player's progress towards an achievement.
/// </summary>
public record AchievementProgressionState
{
    #region Variables

    /// <summary>
    /// The achievement that the state is for.
    /// </summary>
    public required Guid AchievementId { get; init; }

    /// <summary>
    /// Whether the prerequisites are completed, so that progress counts. This doesn't mean the achievement is completed.
    /// </summary>
    public bool Unlocked { get; init; }

    /// <summary>
    /// When the achievement was completed, or null if it isn't yet.
    /// </summary>
    public DateTimeOffset? CompletedTime { get; init; }

    /// <summary>
    /// The progress for each requirement, by requirement id.
    /// </summary>
    public IReadOnlyDictionary<Guid, IAchievementProgress> Progressions { get; init; } = new Dictionary<Guid, IAchievementProgress>();

    /// <summary>
    /// Whether the platform still has to be told about this state.
    /// </summary>
    public bool IsSyncPending { get; init; }

    #endregion

    #region Api

    /// <summary>
    /// Gets the overall progress, from 0 to 1, with each requirement counting equally.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A completed achievement is always 1, even if its requirements were changed later.</item>
    /// <item>The result is rounded down, so it's only 1 when every requirement is met.</item>
    /// </list>
    /// </remarks>
    /// <param name="decimals">The number of decimals to round down to.</param>
    public float GetProgress(int decimals = 2)
    {
        if (CompletedTime.HasValue)
        {
            return 1;
        }
        if (Progressions.Count is 0)
        {
            return 0;
        }
        if (Progressions.Values.All(progress => progress.IsComplete))
        {
            return 1;
        }

        // The requirements round down as well, so the average is rounded first to stop that from adding up
        var average = Math.Round(Progressions.Values.Average(progress => (decimal)progress.GetProgress(6)), 5);
        return ProgressRounding.RoundDownIncomplete(average, decimals);
    }

    #endregion
}
