using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Internal.Services;

internal class InMemoryAchievementProgressRepository : IAchievementProgressRepository
{
    #region Variables

    private readonly ConcurrentDictionary<string, ConcurrentDictionary<Guid, AchievementProgressionState>> _players = new();

    #endregion

    #region IAchievementProgressRepository

    public Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetProgressAsync(string playerId, CancellationToken cancellationToken = default)
    {
        IReadOnlyCollection<AchievementProgressionState> states = _players.TryGetValue(playerId, out var playerStates)
            ? [.. playerStates.Values]
            : [];

        return Task.FromResult(Out.Success(states));
    }

    public Task<Output> SaveProgressAsync(string playerId, IReadOnlyCollection<AchievementProgressionState> progressionStates, CancellationToken cancellationToken = default)
    {
        var playerStates = _players.GetOrAdd(playerId, _ => new());
        foreach (var state in progressionStates)
        {
            playerStates[state.AchievementId] = state;
        }

        return Task.FromResult(Out.Success());
    }

    #endregion
}
