using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.UnitTests._Helpers;

public class TestPlatformDescriptor : AchievementPlatformDescriptor<TestPlatform>
{
    #region AchievementPlatformDescriptor Overrides

    public override AchievementPlatformName PlatformName => AchievementPlatformName.Steam;

    #endregion
}
