using Godot;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[Tool]
[GlobalClass]
public partial class GodotAchievementSessionPolicy: Resource
{
    [Export]
    public AchievementSessionCompletionBehavior CompletionBehavior { get; set; }

    [Export]
    public AchievementSessionPersistenceMode PersistenceMode { get; set; }
}
