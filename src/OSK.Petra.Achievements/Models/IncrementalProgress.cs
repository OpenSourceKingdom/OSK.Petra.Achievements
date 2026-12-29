using System;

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

    public float GetProgressionPercentage(int decimals = 2)
        => TargetValue is 0
            ? 0
            : MathF.Round((float)CurrentValue / TargetValue, decimals);

    #endregion
}
