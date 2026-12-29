using OSK.Operations.Outputs.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// Tracks a player's achievements while they play something, such as a match, a level or a menu.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Disposing a session that wasn't ended ends it as <see cref="AchievementSessionResult.Abandoned"/>.</item>
/// </list>
/// </remarks>
public interface IAchievementSession : IAsyncDisposable
{
    /// <summary>
    /// Raised when the state of an achievement changes, after it's saved.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Progress that only counts when the session ends, or that is only kept for the session, is raised without being saved.</item>
    /// <item><see cref="AchievementSyncFailedEvent"/> is raised when the platform couldn't be updated. The progress is still saved, and it's tried again later.</item>
    /// </list>
    /// </remarks>
    event Action<IAchievementSystemEvent>? OnAchievementEvent;

    /// <summary>
    /// The player that progress is loaded and saved for.
    /// </summary>
    string PlayerId { get; }

    /// <summary>
    /// Gets every achievement in the session with the player's current progress, including ones that are locked or secret.
    /// </summary>
    IReadOnlyCollection<AchievementStatePair> GetAchievements();

    /// <summary>
    /// Updates the player's achievements for something that happened in the game.
    /// </summary>
    /// <param name="achievementEvent">What happened.</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    /// <returns>An error if the progress couldn't be saved, or the session has ended. The event wasn't counted in either case.</returns>
    ValueTask<Output> ProcessEventAsync(IAchievementProgressEvent achievementEvent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends the session, and counts the progress that depends on how it ended.
    /// </summary>
    /// <param name="result">How the session ended.</param>
    /// <param name="cancellationToken">Cancels ending the session.</param>
    /// <returns>An error if the progress couldn't be saved. The session stays active, so it can be tried again.</returns>
    Task<Output> EndAsync(AchievementSessionResult result, CancellationToken cancellationToken = default);
}
