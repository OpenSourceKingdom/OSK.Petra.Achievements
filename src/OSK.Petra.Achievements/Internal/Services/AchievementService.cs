using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Internal.Services;

internal class AchievementService(IAchievementSessionHandler sessionHandler, IServiceProvider services) : IAchievementService
{
    #region IAchievementService

    public async ValueTask<Output> ProcessEventAsync(IAchievementProgressEvent achievementEvent, CancellationToken cancellationToken = default)
    {
        if (achievementEvent is null)
        {
            throw new ArgumentNullException(nameof(achievementEvent));
        }

        return await PageHelper.ExecuteAsync(
            async (skip, take, ct) => await sessionHandler.GetAchievementDetailsByEventAsync(achievementEvent, skip, take, cancellationToken),
            async (achievementStatePairs, ct) =>
            {
                foreach (var pair in achievementStatePairs)
                {
                    if (pair.ProgressionState.CompletedTime.HasValue || !pair.ProgressionState.Unlocked)
                    {
                        continue;
                    }

                    var completedRequirements = pair.ProgressionState.Progressions.Values.Count(progress => progress.IsComplete);
                    var context = new AchievementProgressionContext(achievementEvent, services);
                    foreach (var requirement in pair.Achievement.Requirements)
                    {
                        var currentProgress = pair.ProgressionState.Progressions.TryGetValue(requirement.Id, out var progress)
                            ? progress
                            : requirement.GetInitialProgressState();

                        context.AchievementProgresses[requirement.Id] = currentProgress;
                        requirement.ProcessEvent(context);

                        if (!currentProgress.IsComplete && context.AchievementProgresses[requirement.Id].IsComplete)
                        {
                            completedRequirements++;
                        }
                    }

                    var updateProgressOutput = await sessionHandler.UpdateProgressAsync(pair.Achievement.Id, context.AchievementProgresses.Values, cancellationToken);
                    if (!updateProgressOutput.IsSuccessful)
                    {
                        return updateProgressOutput;
                    }
                }

                return Out.Success();
            }, cancellationToken: cancellationToken);
    }

    #endregion
}
