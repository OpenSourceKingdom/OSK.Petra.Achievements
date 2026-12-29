using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.UnitTests._Helpers;

public class TestAchievement(params TestRequirement[] requirements) : IAchievementDefinition
{
    #region IAchievementDefinition

    public Guid Id { get; init; } = Guid.NewGuid();

    public Dictionary<AchievementPlatformName, string> ExternalIds { get; init; } = new() { [AchievementPlatformName.Steam] = "steam-id" };

    public AchievementVisibility Visibility { get; init; }

    public string Category => "Test";

    public string Name => "Test Achievement";

    public int Points => 0;

    public AchievementMilestoneInterval MilestoneInterval { get; init; }

    public AchievementSessionPolicy? SessionPolicy { get; init; }

    public ICollection<Guid> PrerequisiteAchievementIds { get; init; } = [];

    public ICollection<IAchievementRequirement> Requirements => requirements;

    #endregion
}
