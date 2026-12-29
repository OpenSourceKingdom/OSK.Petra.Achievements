using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.UnitTests._Helpers;

public class TestAchievement(params TestRequirement[] requirements) : IAchievement
{
    #region IAchievement

    public Guid Id { get; init; } = Guid.NewGuid();

    public Dictionary<AchievementPlatformName, string> ExternalIds { get; } = [];

    public AchievementVisibility Visibility => AchievementVisibility.Visible;

    public string Category => "Test";

    public string Name => "Test Achievement";

    public int Points => 0;

    public AchievementSessionPolicy? SessionPolicy { get; init; }

    public ICollection<Guid> PrerequisiteAchievementIds { get; init; } = [];

    public ICollection<IAchievementRequirement> Requirements => requirements;

    #endregion
}
