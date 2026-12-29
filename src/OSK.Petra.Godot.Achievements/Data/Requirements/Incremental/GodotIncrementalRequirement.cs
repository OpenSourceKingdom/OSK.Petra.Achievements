using Godot;
using System;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Godot.Achievements.Data.Achievements;

namespace OSK.Petra.Godot.Achievements.Data.Requirements.Incremental;

[Tool]
[GlobalClass]
public partial class GodotIncrementalRequirement : GodotAchievementRequirement<IIncrementalAchievementEvent, IncrementalProgress>
{
    #region Variables

    [Export]
    private int _initivalValue;

    [Export]
    private int _completionValue;

    [Export]
    private AchievementTargetMatcher _targetMatcher;

    #endregion

    #region GodotAchievementRequirement Overrides

    public override IAchievementProgress GetInitialProgressState()
        => new IncrementalProgress()
        {
            RequirementId = Id,
            CurrentValue = _initivalValue,
            TargetValue = _completionValue
        };

    public override IAchievementProgress RestoreProgress(IAchievementProgress savedProgress)
        => savedProgress is IncrementalProgress progress
            ? progress with { TargetValue = _completionValue }
            : GetInitialProgressState();

    protected override void ProcessRequirement(AchievementProgressionContext context, IIncrementalAchievementEvent progressEvent, IncrementalProgress currentProgress)
    {
        if (progressEvent is null || currentProgress.IsComplete)
        {
            return;
        }

        if (_targetMatcher is not null && !_targetMatcher.MatchesTarget(progressEvent.Target))
        {
            return;
        }

        context.SetProgress(Id, new IncrementalProgress()
        {
            RequirementId = Id, 
            CurrentValue = Math.Clamp(currentProgress.CurrentValue + 1, 0, currentProgress.TargetValue), 
            TargetValue = currentProgress.TargetValue
        });
    }

    #endregion
}
