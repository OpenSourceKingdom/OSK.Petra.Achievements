using Microsoft.Extensions.Logging;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Internal.Services;

internal partial class AchievementSession(string playerId, IReadOnlyCollection<AchievementEntry> entries, IAchievementProgressRepository repository,
    IAchievementPlatform? platform, IServiceProvider services, ILogger logger, Action onEnded) : IAchievementSession
{
    #region Variables

    // Syncing has its own lock, so that a slow platform doesn't hold up the game's events
    private readonly SemaphoreSlim _stateLock = new(1, 1);
    private readonly SemaphoreSlim _syncLock = new(1, 1);

    public bool IsActive { get; private set; } = true;

    #endregion

    #region IAchievementSession

    public event Action<IAchievementSystemEvent>? OnAchievementEvent;

    public string PlayerId => playerId;

    public IReadOnlyCollection<AchievementStatePair> GetAchievements()
        => [.. entries.Select(entry => CreatePair(entry, entry.Current))];

    public async ValueTask<Output> ProcessEventAsync(IAchievementProgressEvent achievementEvent, CancellationToken cancellationToken = default)
    {
        if (achievementEvent is null)
        {
            throw new ArgumentNullException(nameof(achievementEvent));
        }

        var events = new List<IAchievementSystemEvent>();

        await _stateLock.WaitAsync(cancellationToken);
        try
        {
            if (!IsActive)
            {
                return CreateEndedOutput();
            }

            var commitOutput = await CommitAsync(GetEventChanges(achievementEvent), events, cancellationToken);
            if (!commitOutput.IsSuccessful)
            {
                return commitOutput;
            }
        }
        finally
        {
            _stateLock.Release();
        }

        RaiseEvents(events);

        // Platforms often limit how many updates they accept, so other progress waits for the end of the session
        if (events.OfType<AchievementCompletedEvent>().Any())
        {
            await SyncAsync(completedOnly: true, cancellationToken);
        }

        return Out.Success();
    }

    public async Task<Output> EndAsync(AchievementSessionResult result, CancellationToken cancellationToken = default)
    {
        var events = new List<IAchievementSystemEvent>();

        await _stateLock.WaitAsync(cancellationToken);
        try
        {
            if (!IsActive)
            {
                return CreateEndedOutput();
            }

            var commitOutput = await CommitAsync(GetEndChanges(result), events, cancellationToken);
            if (!commitOutput.IsSuccessful)
            {
                return commitOutput;
            }

            IsActive = false;
            foreach (var entry in entries)
            {
                entry.Current = entry.Saved;
            }
        }
        finally
        {
            _stateLock.Release();
        }

        // The player's next session can only start once this one no longer saves anything
        try
        {
            RaiseEvents(events);
            await SyncAsync(completedOnly: false, cancellationToken);
        }
        finally
        {
            onEnded();
        }

        return Out.Success();
    }

    // A session that already ended ignores this
    public async ValueTask DisposeAsync()
        => await EndAsync(AchievementSessionResult.Abandoned);

    #endregion

    #region Api

    /// <summary>
    /// Sends the saved states to the platform that it doesn't have yet, in a single update.
    /// </summary>
    /// <param name="completedOnly">Whether to only send completed achievements, and leave other progress for later.</param>
    /// <param name="cancellationToken">Cancels the update.</param>
    public async Task SyncAsync(bool completedOnly, CancellationToken cancellationToken = default)
    {
        if (platform is null)
        {
            return;
        }

        var events = new List<IAchievementSystemEvent>();

        await _syncLock.WaitAsync(cancellationToken);
        try
        {
            var pendingStates = await GetPendingStatesAsync(completedOnly, cancellationToken);
            if (pendingStates.Length is 0)
            {
                return;
            }

            AchievementStatePair[] pairs = [.. pendingStates.Select(pending => CreatePair(pending.Entry, pending.State))];
            var updateOutput = await platform.UpdateAchievementProgressAsync(pairs, cancellationToken);
            if (updateOutput.IsSuccessful)
            {
                await MarkSyncedAsync(pendingStates, cancellationToken);
            }
            else
            {
                LogSyncFailedWarning(logger, pairs.Length, platform.Name, updateOutput.GetErrorString());
                events.Add(new AchievementSyncFailedEvent(pairs, updateOutput));
            }
        }
        finally
        {
            _syncLock.Release();
        }

        RaiseEvents(events);
    }

    #endregion

    #region Helpers

    private List<AchievementChange> GetEventChanges(IAchievementProgressEvent achievementEvent)
    {
        var changes = new List<AchievementChange>();
        foreach (var entry in entries.Where(IsInProgress))
        {
            var requirements = entry.Achievement.Requirements.Where(requirement => requirement.CanProcess(achievementEvent)).ToArray();
            if (requirements.Length is 0)
            {
                continue;
            }

            var context = new AchievementProgressionContext(achievementEvent, services);
            foreach (var progression in entry.Current.Progressions)
            {
                context.AchievementProgresses[progression.Key] = progression.Value;
            }
            foreach (var requirement in requirements)
            {
                requirement.ProcessEvent(context);
            }

            var state = entry.Current;
            if (context.AchievementProgresses.Any(progress => !progress.Value.Equals(state.Progressions[progress.Key])))
            {
                state = state with { Progressions = context.AchievementProgresses };
            }

            var countsImmediately = GetCompletionBehavior(entry) is AchievementSessionCompletionBehavior.Immediate;
            if (countsImmediately && AreRequirementsMet(state))
            {
                state = state with { CompletedTime = DateTimeOffset.UtcNow };
            }

            if (!ReferenceEquals(state, entry.Current))
            {
                changes.Add(new AchievementChange(entry, state, countsImmediately && (state.CompletedTime.HasValue || KeepsProgress(entry))));
            }
        }

        return changes;
    }

    private List<AchievementChange> GetEndChanges(AchievementSessionResult result)
    {
        var changes = new List<AchievementChange>();
        foreach (var entry in entries.Where(IsInProgress).Where(entry => IsCountedAtEnd(GetCompletionBehavior(entry), result)))
        {
            if (AreRequirementsMet(entry.Current))
            {
                changes.Add(new AchievementChange(entry, entry.Current with { CompletedTime = DateTimeOffset.UtcNow }, ShouldSave: true));
            }
            else if (KeepsProgress(entry) && !ReferenceEquals(entry.Current, entry.Saved))
            {
                changes.Add(new AchievementChange(entry, entry.Current, ShouldSave: true));
            }
        }

        return changes;
    }

    // Nothing is changed until it's saved, so that a failed save can be tried again
    private async Task<Output> CommitAsync(List<AchievementChange> changes, List<IAchievementSystemEvent> events, CancellationToken cancellationToken)
    {
        changes.AddRange(GetUnlockChanges(changes));

        var changesToApply = changes
            .Select(change => change.ShouldSave ? change with { State = change.State with { IsSyncPending = true } } : change)
            .ToArray();

        var statesToSave = changesToApply.Where(change => change.ShouldSave).Select(change => change.State).ToArray();
        if (statesToSave.Length > 0)
        {
            var saveOutput = await repository.SaveProgressAsync(playerId, statesToSave, cancellationToken);
            if (!saveOutput.IsSuccessful)
            {
                LogSaveFailedError(logger, saveOutput.GetErrorString());
                return saveOutput;
            }
        }

        foreach (var (entry, state, shouldSave) in changesToApply)
        {
            var previousState = entry.Current;
            var previousSavedState = entry.Saved;
            entry.Current = state;
            if (shouldSave)
            {
                entry.Saved = state;
            }

            var pair = CreatePair(entry, state);
            if (!previousState.Unlocked)
            {
                events.Add(new AchievementUnlockedEvent(pair));
            }
            if (!ReferenceEquals(previousState.Progressions, state.Progressions))
            {
                events.Add(new AchievementProgressUpdatedEvent(pair));
            }

            // Progress that isn't saved can still be lost when the session ends, so it would be misleading to announce it
            var milestone = GetMilestone(entry.Achievement, state);
            if (shouldSave && !state.CompletedTime.HasValue && milestone > GetMilestone(entry.Achievement, previousSavedState))
            {
                events.Add(new AchievementMilestoneReachedEvent(pair, milestone));
            }
            if (state.CompletedTime.HasValue)
            {
                events.Add(new AchievementCompletedEvent(pair, state.CompletedTime.Value));
            }
        }

        return Out.Success();
    }

    private AchievementChange[] GetUnlockChanges(List<AchievementChange> changes)
    {
        if (!changes.Any(change => change.State.CompletedTime.HasValue))
        {
            return [];
        }

        var completedIds = entries.Where(entry => entry.Current.CompletedTime.HasValue)
            .Concat(changes.Where(change => change.State.CompletedTime.HasValue).Select(change => change.Entry))
            .Select(entry => entry.Achievement.Id)
            .ToHashSet();

        return [.. entries
            .Where(entry => !entry.Current.Unlocked && entry.Achievement.PrerequisiteAchievementIds.All(completedIds.Contains))
            .Select(entry => new AchievementChange(entry, entry.Current with { Unlocked = true }, ShouldSave: true))];
    }

    private async Task<(AchievementEntry Entry, AchievementProgressionState State)[]> GetPendingStatesAsync(bool completedOnly, CancellationToken cancellationToken)
    {
        await _stateLock.WaitAsync(cancellationToken);
        try
        {
            return [.. entries
                .Where(entry => entry.Saved.IsSyncPending && (!completedOnly || entry.Saved.CompletedTime.HasValue))
                .Select(entry => (entry, entry.Saved))];
        }
        finally
        {
            _stateLock.Release();
        }
    }

    private async Task MarkSyncedAsync((AchievementEntry Entry, AchievementProgressionState State)[] syncedStates, CancellationToken cancellationToken)
    {
        await _stateLock.WaitAsync(cancellationToken);
        try
        {
            // Anything that changed while it was being sent has to be sent again
            var syncedEntries = syncedStates
                .Where(synced => ReferenceEquals(synced.Entry.Saved, synced.State))
                .Select(synced => (synced.Entry, State: synced.State with { IsSyncPending = false }))
                .ToArray();
            if (syncedEntries.Length is 0)
            {
                return;
            }

            var saveOutput = await repository.SaveProgressAsync(playerId, [.. syncedEntries.Select(synced => synced.State)], cancellationToken);
            if (!saveOutput.IsSuccessful)
            {
                // The states stay pending, and sending them twice does no harm
                LogSaveFailedError(logger, saveOutput.GetErrorString());
                return;
            }

            foreach (var (entry, state) in syncedEntries)
            {
                entry.Current = ReferenceEquals(entry.Current, entry.Saved)
                    ? state
                    : entry.Current with { IsSyncPending = false };
                entry.Saved = state;
            }
        }
        finally
        {
            _stateLock.Release();
        }
    }

    private void RaiseEvents(List<IAchievementSystemEvent> events)
    {
        foreach (var achievementEvent in events)
        {
            OnAchievementEvent?.Invoke(achievementEvent);
        }
    }

    private Output CreateEndedOutput()
        => Out.InvalidRequest($"The achievement session for player {playerId} has already ended.");

    private static AchievementStatePair CreatePair(AchievementEntry entry, AchievementProgressionState state)
        => new() { Achievement = entry.Achievement, ProgressionState = state };

    private static int GetMilestone(IAchievementDefinition achievement, AchievementProgressionState state)
    {
        var interval = (int)achievement.MilestoneInterval;
        if (interval is 0 || achievement.Visibility is AchievementVisibility.Secret)
        {
            return 0;
        }

        var percentage = (int)Math.Round(state.GetProgress() * 100);
        return percentage / interval * interval;
    }

    private static bool IsInProgress(AchievementEntry entry)
        => entry.Current.Unlocked && !entry.Current.CompletedTime.HasValue;

    private static bool AreRequirementsMet(AchievementProgressionState state)
        => state.Progressions.Values.All(progress => progress.IsComplete);

    private static AchievementSessionCompletionBehavior GetCompletionBehavior(AchievementEntry entry)
        => entry.Achievement.SessionPolicy?.CompletionBehavior ?? AchievementSessionCompletionBehavior.Immediate;

    private static bool KeepsProgress(AchievementEntry entry)
        => entry.Achievement.SessionPolicy is null or { PersistenceMode: AchievementSessionPersistenceMode.Always };

    private static bool IsCountedAtEnd(AchievementSessionCompletionBehavior behavior, AchievementSessionResult result)
        => result switch
        {
            AchievementSessionResult.Succeeded => behavior is AchievementSessionCompletionBehavior.OnSuccess or AchievementSessionCompletionBehavior.OnFinished,
            AchievementSessionResult.Failed => behavior is AchievementSessionCompletionBehavior.OnFailure or AchievementSessionCompletionBehavior.OnFinished,
            _ => false
        };

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, level: LogLevel.Error, "Achievement progress could not be saved. Error: {error}")]
    private static partial void LogSaveFailedError(ILogger logger, string error);

    [LoggerMessage(eventId: 2, level: LogLevel.Warning, "{achievementCount} achievements could not be updated on {platformName}, and will be tried again later. Error: {error}")]
    private static partial void LogSyncFailedWarning(ILogger logger, int achievementCount, AchievementPlatformName platformName, string error);

    #endregion
}
