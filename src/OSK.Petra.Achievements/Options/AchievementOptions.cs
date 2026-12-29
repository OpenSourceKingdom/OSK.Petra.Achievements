using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Options;

/// <summary>
/// Options for the achievement system.
/// </summary>
public class AchievementOptions
{
    /// <summary>
    /// The platform that the game is running on, or null if achievements aren't sent to one.
    /// </summary>
    public AchievementPlatformName? Platform { get; set; }
}
