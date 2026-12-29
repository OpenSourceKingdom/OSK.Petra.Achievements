using OSK.Hexagonal.MetaData;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;
using System.Threading;
using System.Threading.Tasks;

namespace OSK.Petra.Achievements.Ports;

/// <summary>
/// The entry point for tracking achievements.
/// </summary>
[HexagonalIntegration(HexagonalIntegrationType.LibraryProvided, HexagonalIntegrationType.ConsumerPointOfEntry)]
public interface IAchievementSystem
{
    /// <summary>
    /// Loads a player's achievements and starts tracking them.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>A player can only have one active session at a time.</item>
    /// <item>Players who should earn achievements together can share one session, but it's only saved for the player it was started with.</item>
    /// <item>If the platform can't be reached, the session's progress is only saved. The platform is updated the next time the player starts a session.</item>
    /// <item>The platform comes from <see cref="IAchievementPlatformProvider"/>. Only achievements with an id for it are tracked, or all of them if there's no platform.</item>
    /// </list>
    /// </remarks>
    /// <param name="playerId">Identifies the player whose progress is loaded and saved.</param>
    /// <param name="cancellationToken">Cancels starting the session.</param>
    /// <returns>The session, or an error if the player already has one or their progress couldn't be loaded.</returns>
    Task<Output<IAchievementSession>> StartSessionAsync(string playerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates the achievements of every active session for something that happened in the game.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>To update a single player, use <see cref="IAchievementSession.ProcessEventAsync"/> on their session.</item>
    /// <item>Events are ignored while there are no sessions.</item>
    /// </list>
    /// </remarks>
    /// <param name="achievementEvent">What happened.</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>The first error, if any session couldn't be updated.</returns>
    ValueTask<Output> ProcessEventAsync(IAchievementProgressEvent achievementEvent, CancellationToken cancellationToken = default);
}
