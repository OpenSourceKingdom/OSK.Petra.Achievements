using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Platforms.Local.UnitTests._Helpers;

public record DistanceProgress(Guid RequirementId, double Meters, string[] Places) : IAchievementProgress
{
    #region IAchievementProgress

    public bool IsComplete => Meters >= 100;

    public float GetProgress(int decimals = 2) => IsComplete ? 1 : 0;

    #endregion
}
