using Godot;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// The list of achievements in the game.
/// </summary>
[GlobalClass]
public partial class AchievementInformationResource : Resource
{
	/// <summary>
	/// Every achievement, including ones that are only on some platforms.
	/// </summary>
	[Export]
	public AchievementDefinitionResource[] Achievements { get; set; }
}
