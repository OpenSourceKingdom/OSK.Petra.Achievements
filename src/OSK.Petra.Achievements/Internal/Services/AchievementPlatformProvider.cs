using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Internal.Services;

// The platform is optional, so games without one don't have to register anything
internal class AchievementPlatformProvider(IAchievementPlatform? platform = null) : IAchievementPlatformProvider
{
    #region IAchievementPlatformProvider

    public IAchievementPlatform? GetPlatform(string playerId) => platform;

    #endregion
}
