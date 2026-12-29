using Godot;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// Decides when an achievement's progress counts, and whether it's kept between sessions.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>By default, progress counts immediately and is always kept. Leaving the policy empty on the achievement does the same.</item>
/// </list>
/// </remarks>
[Tool]
[GlobalClass]
public partial class AchievementSessionPolicyResource: Resource
{
    /// <summary>
    /// When progress counts.
    /// </summary>
    [Export]
    public AchievementSessionCompletionBehavior CompletionBehavior { get; set; }

    /// <summary>
    /// What happens to partial progress when a session ends.
    /// </summary>
    [Export]
    public AchievementSessionPersistenceMode PersistenceMode { get; set; }
}
