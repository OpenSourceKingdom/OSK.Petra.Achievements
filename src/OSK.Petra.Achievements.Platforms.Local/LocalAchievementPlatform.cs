using Microsoft.Extensions.Logging;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Platforms.Local;

internal partial class LocalAchievementPlatform(IAchievementProgresssRepository progresssRepository, ILogger<LocalAchievementPlatform> logger) : IAchievementPlatform 
{
    #region IAchievementPlatform

    public AchievementPlatformName Name => AchievementPlatformName.Local;

    public Task<Output> InitializeAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Out.Success());
    }

    public async Task<Output<AchievementProgressionState>> UpdateAchievementProgressAsync(IAchievement achievement, AchievementProgressionState progressionState, CancellationToken cancellationToken = default)
    {
        LogAchievementInformation(logger, progressionState.AchievementId, progressionState.Progressions.Count);
        foreach (var progress in progressionState.Progressions.Values)
        {
            switch (progress)
            {
                case IncrementalProgress incrementalProgress:
                    var updateOutput = await progresssRepository.SaveProgressAsync(progressionState, cancellationToken);
                    if (!updateOutput.IsSuccessful)
                    {
                        return updateOutput;
                    }

                    LogIncrementalAchievmentProgressInformation(logger, progressionState.AchievementId, progress.RequirementId, incrementalProgress.CurrentValue, incrementalProgress.TargetValue);
                    break;
                default:
                    LogUnknownAchievmentProgressInformation(logger, progress.GetType());
                    break;
            }
        }

        return Out.Success(progressionState);
    }

    public async Task<Output<AchievementProgressionState>> UnlockAchievementAsync(IAchievement achievement, CancellationToken cancellationToken = default)
    {
        var getProgressOutput = await progresssRepository.GetProgressAsync(achievement.Id, cancellationToken);

        AchievementProgressionState? progressionState = null;
        if (getProgressOutput.IsSuccessful)
        {
            if (getProgressOutput.Data.Unlocked)
            {
                return getProgressOutput;
            }

            progressionState = getProgressOutput.Data;
        }
        else if (getProgressOutput.StatusCode.Status != OutputStatus.DataNotFound)
        {
            return getProgressOutput;
        }

        progressionState ??= new AchievementProgressionState()
        {
            AchievementId = achievement.Id,
            Progressions = achievement.Requirements.ToDictionary(requirement => requirement.Id, requirement => requirement.GetInitialProgressState())
        };

        progressionState.Unlocked = true;
        return await progresssRepository.SaveProgressAsync(progressionState);
    }

    public async Task<Output<AchievementProgressionState>> GetProgressAsync(IAchievement achievement, CancellationToken cancellationToken = default)
    {
        var getCurrentProgressOutput = await progresssRepository.GetProgressAsync(achievement.Id, cancellationToken);
        if (!getCurrentProgressOutput.IsSuccessful)
        {
            return getCurrentProgressOutput;
        }

        foreach (var key in getCurrentProgressOutput.Data.Progressions.Keys.ToArray())
        {
            var progress = getCurrentProgressOutput.Data.Progressions[key];
            switch (progress)
            {
                case IncrementalProgress incrementalProgress:
                    getCurrentProgressOutput.Data.Progressions[key] = new IncrementalProgress()
                    {
                        RequirementId = key,
                        CurrentValue = incrementalProgress.CurrentValue,
                        TargetValue = ((IncrementalProgress)achievement.Requirements.First(req => req.Id == key).GetInitialProgressState()).TargetValue
                    };
                    break;
            }
        }

        return Out.Success(getCurrentProgressOutput.Data);
    }

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, level: LogLevel.Information, "Achievement {achievementId} with {totalRequirements} was updated.")]
    private static partial void LogAchievementInformation(ILogger logger, Guid achievementId, int totalRequirements);

    [LoggerMessage(eventId: 2, level: LogLevel.Information, "An unknown achievement progress was encountered. Progress Type: {progressType}")]
    private static partial void LogUnknownAchievmentProgressInformation(ILogger logger, Type progressType);
    
    [LoggerMessage(eventId: 3, level: LogLevel.Information, "Incremental progress for achievementId: {achievementId} had requirement {requirementId} updated. Current Value: {currentValue} Target Value: {targetValue}")]
    private static partial void LogIncrementalAchievmentProgressInformation(ILogger logger, Guid achievementId, Guid requirementId, int currentValue, int targetValue);

    #endregion
}
