using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.UnitTests._Helpers;

public class TestRequirement(int targetValue, int initialValue = 0, string target = "enemy") : IAchievementRequirement
{
    #region IAchievementRequirement

    public Guid Id { get; init; } = Guid.NewGuid();

    public bool CanProcess(IAchievementProgressEvent progressEvent)
        => progressEvent is TestProgressEvent;

    public void ProcessEvent(AchievementProgressionContext context)
    {
        if (((TestProgressEvent)context.AchievementEvent).Target == target
            && context.TryGetProgress(Id, out var progress)
            && progress is IncrementalProgress { IsComplete: false } incrementalProgress)
        {
            context.SetProgress(Id, incrementalProgress with { CurrentValue = incrementalProgress.CurrentValue + 1 });
        }
    }

    public IAchievementProgress GetInitialProgressState()
        => new IncrementalProgress { RequirementId = Id, CurrentValue = initialValue, TargetValue = targetValue };

    public IAchievementProgress RestoreProgress(IAchievementProgress savedProgress)
        => (IncrementalProgress)savedProgress with { TargetValue = targetValue };

    #endregion
}
