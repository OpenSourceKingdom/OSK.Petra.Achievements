using Godot;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[GlobalClass]
public partial class GodotAchievementPlatformId: Resource
{
    [Export]
    public GodotAchievementPlatformName PlatformName { get; set; }

    [Export]
    public string Id { get; set; }
}
