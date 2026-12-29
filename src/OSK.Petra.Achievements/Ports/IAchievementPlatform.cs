using OSK.Operations.Outputs.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Ports;

/// <summary>
/// A platform that shows a player's achievements, such as Steam or Google Play.
/// </summary>
public interface IAchievementPlatform
{
    /// <summary>
    /// The name that's used to find each achievement's id in <see cref="IAchievement.ExternalIds"/>.
    /// </summary>
    AchievementPlatformName Name { get; }

    /// <summary>
    /// Prepares the platform. This is called each time a session is started with it.
    /// </summary>
    Task<Output> InitializeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the player's progress on the platform.
    /// </summary>
    /// <param name="achievements">The achievements that have an id for the platform.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The states the platform has, or an error if it couldn't be reached. Leave out achievements that it has no progress for.</returns>
    Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetProgressAsync(IReadOnlyCollection<IAchievement> achievements, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the platform to match the player's state.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The state is the total progress, not what was added, and it can be sent more than once.</item>
    /// <item>This is called for all new progress when an achievement is completed, and when a session starts or ends.</item>
    /// </list>
    /// </remarks>
    /// <param name="achievement">The achievement to update.</param>
    /// <param name="progressionState">The player's state.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An error if the platform wasn't updated. It's tried again later.</returns>
    Task<Output> UpdateAchievementProgressAsync(IAchievement achievement, AchievementProgressionState progressionState, CancellationToken cancellationToken = default);
}
