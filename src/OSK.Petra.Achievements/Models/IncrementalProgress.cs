using System;
using OSK.Petra.Achievements.Internal;

namespace OSK.Petra.Achievements.Models;

public readonly struct IncrementalProgress : IAchievementProgress
{
    #region Variables

    public readonly int CurrentValue { get; init; }

    public readonly int TargetValue { get; init; }

    #endregion

    #region IAchievementProgress

    public Guid RequirementId { get; init; }

    public bool IsComplete => CurrentValue >= TargetValue;

    public float GetProgress(int decimals = 2)
        => IsComplete
            ? 1
            : TargetValue <= 0
                ? 0
                : ProgressRounding.RoundDownIncomplete((decimal)CurrentValue / TargetValue, decimals);

    #endregion
}
