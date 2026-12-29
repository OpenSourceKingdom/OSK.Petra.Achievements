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

internal class AchievementSessionHandler(IAchievementProvider achievementProvider, IAchievementPlatformProvider platformProvider) : IAchievementSessionHandler
{
    #region Variables

    private readonly Dictionary<Type, ICollection<Guid>> _knownEventTypes = [];
    private readonly Dictionary<Guid, AchievementStatePair> _progressionStatePairCache = [];

    private IAchievementPlatform _achievementPlatform;

    #endregion

    #region IAchievementSessionHandler

    public event Action<IAchievementSystemEvent> OnAchievementEvent;

    public void Dispose()
    {
        EndSessionAsync(successful: null).GetAwaiter().GetResult();
    }

    public async Task<Output> EndSessionAsync(bool? successful, CancellationToken cancellationToken = default)
    { 
        foreach (var statePair in _progressionStatePairCache.Values)
        {
            var commitOutput = await CommitProgressionStateAsync(statePair, sessionSuccess: successful, cancellationToken);
            if (commitOutput.IsSuccessful)
            {
                return commitOutput;
            }
        }

        return Out.Success();
    }

    public async Task<PaginatedOutput<AchievementStatePair>> GetAchievementDetailsByEventAsync(IAchievementProgressEvent achievementEvent, long skip = 0, long take = 100, CancellationToken cancellationToken = default)
    {
        if (achievementEvent is null)
        {
            throw new ArgumentNullException(nameof(achievementEvent));
        }

        var keyType = achievementEvent.GetType();
        if (!_knownEventTypes.TryGetValue(keyType, out var cachedDetails))
        {
            var getEventAchievementPairsOutput = await PageHelper.ExecuteAsync(
                async (skip, take, cancellationToken) => await achievementProvider.GetAchievementsByEventAsync(achievementEvent, skip, take),
                async (achievements, cancellationToken) =>
                {
                    var achivementIds = new List<Guid>();
                    foreach (var achievement in achievements)
                    {
                        if (!_progressionStatePairCache.TryGetValue(achievement.Id, out var cachedPair))
                        {
                            var getAchievementStatePairOutput = await GetAchievementStatePairAsync(achievement.Id, cancellationToken);
                            if (!getAchievementStatePairOutput.IsSuccessful)
                            {
                                return getAchievementStatePairOutput.As<ICollection<Guid>>();
                            }
                            _progressionStatePairCache[achievement.Id] = cachedPair = getAchievementStatePairOutput.Data;
                        }

                        achivementIds.Add(cachedPair.Achievement.Id);
                    }

                    return Out.Success((ICollection<Guid>)achivementIds);
                }, cancellationToken: cancellationToken);

            if (!getEventAchievementPairsOutput.IsSuccessful)
            {
                return getEventAchievementPairsOutput.AsPage<AchievementStatePair>();
            }

            cachedDetails = getEventAchievementPairsOutput.Data;
            _knownEventTypes[keyType] = cachedDetails;
        }

        return Out.Page(cachedDetails.Skip((int)skip).Take((int)take).Select(id => _progressionStatePairCache[id]), skip, take, cachedDetails.Count);
    }

    public async Task<Output<AchievementProgressionState>> UpdateProgressAsync(Guid achievementId, IEnumerable<IAchievementProgress> progresses, CancellationToken cancellationToken = default)
    {
        if (progresses is null)
        {
            throw new ArgumentNullException(nameof(progresses));
        }
        if (!_progressionStatePairCache.TryGetValue(achievementId, out var cachedPair))
        {
            var getAchievementStatePairOutput = await GetAchievementStatePairAsync(achievementId, cancellationToken);
            if (!getAchievementStatePairOutput.IsSuccessful)
            {
                return getAchievementStatePairOutput.As<AchievementProgressionState>();
            }

            _progressionStatePairCache[achievementId] = cachedPair = getAchievementStatePairOutput.Data;
        }
        if (!cachedPair.ProgressionState.Unlocked)
        {
            return Out.InvalidRequest<AchievementProgressionState>("Not able to update progress for an achievement that is currently locked.");
        }
        if (cachedPair.ProgressionState.CompletedTime.HasValue)
        {
            return Out.Success(cachedPair.ProgressionState);
        }

        cachedPair.ProgressionState.Progressions = progresses.ToDictionary(progress => progress.RequirementId);

        var commitOutput = await CommitProgressionStateAsync(cachedPair, sessionSuccess: null, cancellationToken);
        if (!commitOutput.IsSuccessful)
        {
            return commitOutput.As<AchievementProgressionState>();
        }

        cachedPair.ProgressionState = commitOutput.Data;

        return Out.Success(cachedPair.ProgressionState);
    }

    #endregion

    #region Helpers

    private async Task<Output<AchievementStatePair>> GetAchievementStatePairAsync(Guid achievementId, CancellationToken cancellationToken = default)
    {
        if (_progressionStatePairCache.TryGetValue(achievementId, out var cachedPair))
        {
            return Out.Success(cachedPair);
        }

        var getAchievementResult = await achievementProvider.GetAsync(achievementId, cancellationToken);
        if (!getAchievementResult.IsSuccessful)
        {
            return getAchievementResult.As<AchievementStatePair>();
        }

        var isConnectedOutput = await EnsurePlatformConnectedAsync(cancellationToken);
        if (!isConnectedOutput.IsSuccessful)
        {
            return isConnectedOutput.As<AchievementStatePair>();
        }

        var getProgressState = await _achievementPlatform.GetProgressAsync(getAchievementResult.Data, cancellationToken);
        AchievementProgressionState currentProgressionState;
        if (!getProgressState.IsSuccessful)
        {
            if (getProgressState.StatusCode.Status != OutputStatus.DataNotFound)
            {
                return getProgressState.As<AchievementStatePair>();
            }

            var unlocked = true;
            foreach (var prerequisiteId in getAchievementResult.Data.PrerequisiteAchievementIds)
            {
                var achievementStatePair = await GetAchievementStatePairAsync(prerequisiteId, cancellationToken);
                if (!achievementStatePair.IsSuccessful)
                {
                    return achievementStatePair;
                }

                if (achievementStatePair.Data.ProgressionState.CompletedTime is null)
                {
                    unlocked = false;
                    break;
                }
            }

            currentProgressionState = new AchievementProgressionState()
            {
                AchievementId = achievementId,
                Unlocked = unlocked,
                CompletedTime = null,
                Progressions = []
            };
        }
        else
        {
            currentProgressionState = getProgressState.Data;
        } 

        return Out.Success(new AchievementStatePair()
        {
            Achievement = getAchievementResult.Data,
            ProgressionState = currentProgressionState
        });
    }

    private async Task<Output<AchievementProgressionState>> CommitProgressionStateAsync(AchievementStatePair statePair, bool? sessionSuccess = null, CancellationToken cancellationToken = default)
    {
        if (!IsSessionCompletionPolicyMatched(statePair.Achievement.SessionPolicy, sessionSuccess))
        {
            return Out.Success(statePair.ProgressionState);
        }
        if (statePair.ProgressionState.CompletedTime.HasValue)
        {
            return Out.Success(statePair.ProgressionState);
        }

        var isConnectedOutput = await EnsurePlatformConnectedAsync(cancellationToken);
        if (!isConnectedOutput.IsSuccessful)
        {
            OnAchievementEvent?.Invoke(new AchievementProgressUpdateFailedEvent(statePair.Achievement, isConnectedOutput));
            return isConnectedOutput.As<AchievementProgressionState>();
        }

        var totalCompletedRequirements = statePair.Achievement.Requirements.Count(req => statePair.ProgressionState.Progressions.TryGetValue(req.Id, out var progress) && progress.IsComplete);
        statePair.ProgressionState.CompletedTime = totalCompletedRequirements >= statePair.Achievement.Requirements.Count
            ? DateTimeOffset.UtcNow
            : null;

        if (IsSessionPersistencePolicyMatched(statePair.Achievement.SessionPolicy, statePair.ProgressionState.CompletedTime.HasValue, sessionSuccess))
        {
            var persistOutput = await PersistAchievememtStateAsync(statePair, cancellationToken);
            if (!persistOutput.IsSuccessful)
            {
                return persistOutput.As<AchievementProgressionState>();
            }
        }

        return Out.Success(statePair.ProgressionState);
    }

    private bool IsSessionCompletionPolicyMatched(AchievementSessionPolicy sessionPolicy, bool? sessionSuccess)
    {
        if (sessionPolicy is null || sessionPolicy.CompletionBehavior is AchievementSessionCompletionBehavior.Immediate)
        {
            return true;
        }

        return sessionSuccess switch
        {
            true => sessionPolicy.CompletionBehavior is AchievementSessionCompletionBehavior.OnSuccess,
            false => sessionPolicy.CompletionBehavior is AchievementSessionCompletionBehavior.OnFailure,
            _ => false
        };
    }

    public bool IsSessionPersistencePolicyMatched(AchievementSessionPolicy sessionPolicy, bool completed, bool? sessionSuccess)
    {
        if (sessionPolicy is null || sessionPolicy.PersistenceMode is AchievementSessionPersistenceMode.Always)
        {
            return true;
        }

        return completed && (sessionPolicy.CompletionBehavior is AchievementSessionCompletionBehavior.Immediate || sessionSuccess.HasValue);
    }

    private async Task<Output> PersistAchievememtStateAsync(AchievementStatePair statePair, CancellationToken cancellationToken)
    {
        var updateProgressOutput = await _achievementPlatform.UpdateAchievementProgressAsync(statePair.Achievement, statePair.ProgressionState, cancellationToken);
        if (!updateProgressOutput.IsSuccessful)
        {
            OnAchievementEvent?.Invoke(new AchievementProgressUpdateFailedEvent(statePair.Achievement, updateProgressOutput));
            return updateProgressOutput.As<AchievementProgressionState>();
        }

        OnAchievementEvent?.Invoke(new AchievementProgessUpdatedEvent(statePair.Achievement));
        if (statePair.ProgressionState.CompletedTime.HasValue)
        {
            OnAchievementEvent?.Invoke(new AchievementCompletedEvent(statePair.Achievement, statePair.ProgressionState.CompletedTime.Value));
        }

        if (statePair.ProgressionState.CompletedTime.HasValue)
        {
            var getAchievementDepenenciesOutput = await achievementProvider.GetAchievementsByParentAsync(statePair.Achievement.Id, cancellationToken: cancellationToken);
            if (!getAchievementDepenenciesOutput.IsSuccessful)
            {
                return getAchievementDepenenciesOutput;
            }

            foreach (var dependentAchievement in getAchievementDepenenciesOutput.Data)
            {
                var getDependentProgressStateOutput = await GetAchievementStatePairAsync(dependentAchievement.Id, cancellationToken);
                if (!getDependentProgressStateOutput.IsSuccessful)
                {
                    return getDependentProgressStateOutput;
                }

                var totalDependenciesCompleted = 0;
                foreach (var dependency in dependentAchievement.PrerequisiteAchievementIds)
                {
                    var getDependencyProgressStateOutput = await GetAchievementStatePairAsync(dependency, cancellationToken);
                    if (!getDependencyProgressStateOutput.IsSuccessful)
                    {
                        return getDependencyProgressStateOutput;
                    }
                    if (getDependencyProgressStateOutput.Data.ProgressionState.CompletedTime.HasValue)
                    {
                        totalDependenciesCompleted++;
                    }
                }

                if (totalDependenciesCompleted >= dependentAchievement.PrerequisiteAchievementIds.Count)
                {
                    var saveDependencyStateOutput = await _achievementPlatform.UnlockAchievementAsync(dependentAchievement, cancellationToken);
                    if (!saveDependencyStateOutput.IsSuccessful)
                    {
                        return saveDependencyStateOutput;
                    }

                    OnAchievementEvent?.Invoke(new AchievementUnlockedEvent(dependentAchievement));
                }
            }
        }

        return Out.Success();
    }

    private async Task<Output> EnsurePlatformConnectedAsync(CancellationToken cancellationToken)
    {
        if (_achievementPlatform is null)
        {
            var getPlatformOutput = await platformProvider.GetPlatformAsync(cancellationToken);
            if (!getPlatformOutput.IsSuccessful)
            {
                return getPlatformOutput.As<AchievementProgressionState>();
            }
            _achievementPlatform = getPlatformOutput.Data;
        }

        return Out.Success();
    }

    #endregion
}
