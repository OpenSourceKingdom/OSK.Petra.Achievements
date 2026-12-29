using Godot;
using OSK.Operations.Outputs.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Godot.Achievements.Scripts;

/// <summary>
/// The base for a platform that's added to a <see cref="GodotAchievementPlatformProvider"/>.
/// </summary>
[GlobalClass]
public abstract partial class GodotAchievementPlatform : Node, IAchievementPlatform
{
    #region Variables

    /// <summary>
    /// The name of the platform. <see cref="Node.Name"/> is the name of the node instead.
    /// </summary>
    public abstract AchievementPlatformName PlatformName { get; }

    /// <summary>
    /// Whether this platform can be used where the game is running, such as only on Android.
    /// </summary>
    public abstract bool IsSupported { get; }

    #endregion

    #region IAchievementPlatform

    AchievementPlatformName IAchievementPlatform.Name => PlatformName;

    /// <inheritdoc/>
    public abstract Task<Output> InitializeAsync(CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetProgressAsync(IReadOnlyCollection<IAchievement> achievements, CancellationToken cancellationToken = default);

    /// <inheritdoc/>
    public abstract Task<Output> UpdateAchievementProgressAsync(IAchievement achievement, AchievementProgressionState progressionState, CancellationToken cancellationToken = default);

    #endregion
}
