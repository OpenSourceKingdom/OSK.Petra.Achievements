using OSK.Hexagonal.MetaData;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Models;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace OSK.Petra.Achievements.Ports;

/// <summary>
/// Saves the progress of players, such as to files on their device.
/// </summary>
[HexagonalIntegration(HexagonalIntegrationType.LibraryProvided, HexagonalIntegrationType.ConsumerOptional, HexagonalIntegrationType.IntegrationOptional)]
public interface IAchievementProgressRepository
{
    /// <summary>
    /// Gets everything that was saved for a player.
    /// </summary>
    /// <returns>The saved states, which are empty for a new player.</returns>
    Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetProgressAsync(string playerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves states for a player, replacing the ones for the same achievements.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Save all of the states or none of them, because a failure is treated as if nothing was saved.</item>
    /// </list>
    /// </remarks>
    Task<Output> SaveProgressAsync(string playerId, IReadOnlyCollection<AchievementProgressionState> progressionStates, CancellationToken cancellationToken = default);
}
