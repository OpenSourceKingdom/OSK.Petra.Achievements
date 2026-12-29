using Microsoft.Extensions.Logging;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Internal.Services;

internal partial class AchievementSystem(IAchievementDefinitionProvider definitionProvider, IAchievementProgressRepository repository,
    IAchievementPlatformProvider platformProvider, IServiceProvider services, ILogger<AchievementSystem> logger) : IAchievementSystem
{
    #region Variables

    // A player without a session yet is one that's still being started
    private readonly ConcurrentDictionary<string, AchievementSession?> _sessions = new();

    #endregion

    #region IAchievementSystem

    public async Task<Output<IAchievementSession>> StartSessionAsync(string playerId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(playerId))
        {
            throw new ArgumentException("A player id is required.", nameof(playerId));
        }
        if (!_sessions.TryAdd(playerId, null))
        {
            return Out.DuplicateData<IAchievementSession>($"Player {playerId} already has an active achievement session.");
        }

        var started = false;
        try
        {
            var createOutput = await CreateSessionAsync(playerId, cancellationToken);
            if (!createOutput.IsSuccessful)
            {
                return createOutput.As<IAchievementSession>();
            }

            var session = createOutput.Data;
            await session.SyncAsync(completedOnly: false, cancellationToken);

            _sessions[playerId] = session;
            started = true;

            return Out.Success<IAchievementSession>(session);
        }
        finally
        {
            if (!started)
            {
                _sessions.TryRemove(playerId, out _);
            }
        }
    }

    public async ValueTask<Output> ProcessEventAsync(IAchievementProgressEvent achievementEvent, CancellationToken cancellationToken = default)
    {
        if (achievementEvent is null)
        {
            throw new ArgumentNullException(nameof(achievementEvent));
        }

        var result = Out.Success();
        foreach (var session in _sessions.Values)
        {
            if (session is null or { IsActive: false })
            {
                continue;
            }

            var output = await session.ProcessEventAsync(achievementEvent, cancellationToken);
            if (result.IsSuccessful)
            {
                result = output;
            }
        }

        return result;
    }

    #endregion

    #region Helpers

    private async Task<Output<AchievementSession>> CreateSessionAsync(string playerId, CancellationToken cancellationToken)
    {
        var achievementsOutput = await PageHelper.ExecuteAsync<IAchievementDefinition, IAchievementDefinition>(
            (skip, take, ct) => definitionProvider.GetDefinitionsAsync(skip, take, ct),
            (page, _) => Task.FromResult(Out.Success<ICollection<IAchievementDefinition>>([.. page])),
            cancellationToken: cancellationToken);
        if (!achievementsOutput.IsSuccessful)
        {
            return achievementsOutput.As<AchievementSession>();
        }

        var savedOutput = await repository.GetProgressAsync(playerId, cancellationToken);
        if (!savedOutput.IsSuccessful)
        {
            return savedOutput.As<AchievementSession>();
        }

        var platform = platformProvider.GetPlatform(playerId);
        IAchievementDefinition[] achievements = platform is null
            ? [.. achievementsOutput.Data]
            : [.. achievementsOutput.Data.Where(achievement => IsAvailable(achievement, platform.Name))];
        IReadOnlyCollection<AchievementProgressionState> platformStates = [];
        if (platform is not null)
        {
            var platformOutput = await GetPlatformProgressAsync(platform, achievements, cancellationToken);
            if (platformOutput.IsSuccessful)
            {
                platformStates = platformOutput.Data;
            }
            else
            {
                LogPlatformUnavailableWarning(logger, platform.Name, platformOutput.GetErrorString());
                platform = null;
            }
        }

        var entries = CreateEntries(achievements, savedOutput.Data, platformStates, out var platformChanges);
        LogMissingPrerequisites(entries);
        if (platformChanges.Count > 0)
        {
            var saveOutput = await repository.SaveProgressAsync(playerId, platformChanges, cancellationToken);
            if (!saveOutput.IsSuccessful)
            {
                return saveOutput.As<AchievementSession>();
            }
        }

        return Out.Success(new AchievementSession(playerId, entries, repository, platform, services, logger, () => _sessions.TryRemove(playerId, out _)));
    }

    private void LogMissingPrerequisites(List<AchievementEntry> entries)
    {
        var trackedIds = entries.Select(entry => entry.Achievement.Id).ToHashSet();
        foreach (var entry in entries.Where(entry => !entry.Current.Unlocked))
        {
            foreach (var prerequisiteId in entry.Achievement.PrerequisiteAchievementIds.Where(id => !trackedIds.Contains(id)))
            {
                LogMissingPrerequisiteWarning(logger, entry.Achievement.Name, entry.Achievement.Id, prerequisiteId);
            }
        }
    }

    // Checking the ids instead of asking the platform also works while the player is offline
    private static bool IsAvailable(IAchievementDefinition achievement, AchievementPlatformName platformName)
        => achievement.ExternalIds.TryGetValue(platformName, out var externalId) && !string.IsNullOrWhiteSpace(externalId);

    private static async Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetPlatformProgressAsync(IAchievementPlatform platform,
        IReadOnlyCollection<IAchievementDefinition> achievements, CancellationToken cancellationToken)
    {
        var initializeOutput = await platform.InitializeAsync(cancellationToken);
        return initializeOutput.IsSuccessful
            ? await platform.GetProgressAsync(achievements, cancellationToken)
            : initializeOutput.As<IReadOnlyCollection<AchievementProgressionState>>();
    }

    private static List<AchievementEntry> CreateEntries(IAchievementDefinition[] achievements, IReadOnlyCollection<AchievementProgressionState> savedStates,
        IReadOnlyCollection<AchievementProgressionState> platformStates, out List<AchievementProgressionState> platformChanges)
    {
        var savedLookup = savedStates.ToDictionary(state => state.AchievementId);
        var platformLookup = platformStates.ToDictionary(state => state.AchievementId);
        var completedIds = savedStates.Concat(platformStates)
            .Where(state => state.CompletedTime.HasValue)
            .Select(state => state.AchievementId)
            .ToHashSet();

        platformChanges = [];
        var entries = new List<AchievementEntry>();
        foreach (var achievement in achievements)
        {
            var savedState = savedLookup.GetValueOrDefault(achievement.Id);
            var platformState = platformLookup.GetValueOrDefault(achievement.Id);

            // Local progress is newer than the platform's, so the platform's is only used on a new device
            var progressState = savedState ?? platformState;
            var isCompletedByPlatform = savedState?.CompletedTime is null && platformState?.CompletedTime is not null;

            var state = new AchievementProgressionState
            {
                AchievementId = achievement.Id,
                // The achievement or its prerequisites may have been added in an update, after the player met them
                Unlocked = progressState?.Unlocked is true || completedIds.Contains(achievement.Id) || achievement.PrerequisiteAchievementIds.All(completedIds.Contains),
                CompletedTime = savedState?.CompletedTime ?? platformState?.CompletedTime,
                Progressions = achievement.Requirements.ToDictionary(requirement => requirement.Id, requirement => GetProgress(requirement, progressState)),
                IsSyncPending = savedState?.IsSyncPending is true && !isCompletedByPlatform
            };

            entries.Add(new AchievementEntry(achievement, state));
            if (isCompletedByPlatform || (savedState is null && platformState is not null))
            {
                platformChanges.Add(state);
            }
        }

        return entries;
    }

    private static IAchievementProgress GetProgress(IAchievementRequirement requirement, AchievementProgressionState? state)
        => state is not null && state.Progressions.TryGetValue(requirement.Id, out var progress)
            ? requirement.RestoreProgress(progress)
            : requirement.GetInitialProgressState();

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, level: LogLevel.Warning, "The achievement platform {platformName} is not available, so achievements are only saved locally for this session. Error: {error}")]
    private static partial void LogPlatformUnavailableWarning(ILogger logger, AchievementPlatformName platformName, string error);

    [LoggerMessage(eventId: 2, level: LogLevel.Warning, "Achievement {achievementName} ({achievementId}) can't be unlocked, because its prerequisite {prerequisiteId} is not available in this session. Check that it has an id for the current platform.")]
    private static partial void LogMissingPrerequisiteWarning(ILogger logger, string achievementName, Guid achievementId, Guid prerequisiteId);

    #endregion
}
