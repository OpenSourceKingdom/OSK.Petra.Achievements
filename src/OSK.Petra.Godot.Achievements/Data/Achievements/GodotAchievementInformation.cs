using Godot;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[GlobalClass]
public partial class GodotAchievementInformation : Resource
{
	[Export]
	public GodotAchievement[] Achievements { get; set; }
}
