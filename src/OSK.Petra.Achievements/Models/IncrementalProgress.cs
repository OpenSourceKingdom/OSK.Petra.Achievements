using System;
using OSK.Petra.Achievements.Internal;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// Progress that counts up to a number, such as 40 of 100 kills.
/// </summary>
public readonly struct IncrementalProgress : IAchievementProgress
{
    #region Variables

    /// <summary>
    /// How far the player is.
    /// </summary>
    public readonly int CurrentValue { get; init; }

    /// <summary>
    /// The value to reach.
    /// </summary>
    public readonly int TargetValue { get; init; }

    #endregion

    #region IAchievementProgress

    /// <inheritdoc/>
    public Guid RequirementId { get; init; }

    /// <inheritdoc/>
    public bool IsComplete => CurrentValue >= TargetValue;

    /// <inheritdoc/>
    public float GetProgress(int decimals = 2)
        => IsComplete
            ? 1
            : TargetValue <= 0
                ? 0
                : ProgressRounding.RoundDownIncomplete((decimal)CurrentValue / TargetValue, decimals);

    #endregion
}
