using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Platforms.Local.UnitTests._Helpers;

/// <summary>
/// What <see cref="DistanceProgress"/> would look like after it was renamed.
/// </summary>
public record TravelProgress(Guid RequirementId, double Meters, string[] Places) : IAchievementProgress
{
    #region IAchievementProgress

    public bool IsComplete => Meters >= 100;

    public float GetProgress(int decimals = 2) => IsComplete ? 1 : 0;

    #endregion
}
