using Godot;
using System.Linq;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Godot.Achievements.Scripts;

/// <summary>
/// Uses the first platform configured in the inspector that's supported where the game is running.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Every player uses the same platform. If the game has several local players, override <see cref="GetPlatform"/> to choose who uses it.</item>
/// <item>Achievements are only saved locally when none of the platforms are supported.</item>
/// </list>
/// </remarks>
[GlobalClass]
public partial class GodotAchievementPlatformProvider : Node, IAchievementPlatformProvider
{
    #region Variables

    [Export]
    private GodotAchievementPlatform[] _platforms;

    #endregion

    #region IAchievementPlatformProvider

    /// <inheritdoc/>
    public virtual IAchievementPlatform GetPlatform(string playerId)
        => _platforms?.FirstOrDefault(platform => platform.IsSupported);

    #endregion
}
