using Godot;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// The id of an achievement on one platform.
/// </summary>
[GlobalClass]
public partial class AchievementPlatformIdResource: Resource
{
    /// <summary>
    /// The platform that the id is for.
    /// </summary>
    [Export]
    public AchievementPlatformOption PlatformName { get; set; }

    /// <summary>
    /// The id from the platform's developer tools.
    /// </summary>
    [Export]
    public string Id { get; set; }
}
