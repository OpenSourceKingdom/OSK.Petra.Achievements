using OSK.Operations.Outputs.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;
using OSK.Hexagonal.MetaData;

namespace OSK.Petra.Achievements.Ports;

/// <summary>
/// A platform that shows a player's achievements, such as Steam or Google Play.
/// </summary>
[HexagonalIntegration(HexagonalIntegrationType.IntegrationRequired)]
public interface IAchievementPlatform
{
    /// <summary>
    /// The name that's used to find each achievement's id in <see cref="IAchievementDefinition.ExternalIds"/>.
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
    Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetProgressAsync(IReadOnlyCollection<IAchievementDefinition> achievements, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the platform to match the player's progress on one or more achievements.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The states have the total progress, not what was added, and can be sent more than once.</item>
    /// <item>All new progress is sent together when a session ends, and anything left over is sent when the next one starts. Completed achievements are also sent as soon as they're completed.</item>
    /// <item>If one achievement fails, still update the others before returning the error. All of them are sent again later.</item>
    /// </list>
    /// </remarks>
    /// <param name="achievements">The achievements to update, with the player's progress.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>An error if any of the achievements weren't updated.</returns>
    Task<Output> UpdateAchievementProgressAsync(IReadOnlyCollection<AchievementStatePair> achievements, CancellationToken cancellationToken = default);
}
