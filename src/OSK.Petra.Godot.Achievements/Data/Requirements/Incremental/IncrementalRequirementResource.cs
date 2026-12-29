using Godot;
using System;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Godot.Achievements.Data.Achievements;

namespace OSK.Petra.Godot.Achievements.Data.Requirements.Incremental;

/// <summary>
/// Counts events until a number is reached, such as 100 kills.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Each <see cref="IIncrementalAchievementEvent"/> counts as one.</item>
/// <item>Without a target matcher, every event counts.</item>
/// <item>To continue from an earlier achievement, set the initial value to that achievement's completion value. "Kill 1000" after "kill 600" then starts at 600.</item>
/// </list>
/// </remarks>
[Tool]
[GlobalClass]
public partial class IncrementalRequirementResource : AchievementRequirementResource<IIncrementalAchievementEvent, IncrementalProgress>
{
    #region Variables

    [Export]
    private int _initivalValue;

    [Export]
    private int _completionValue;

    [Export]
    private AchievementTargetMatcher _targetMatcher;

    #endregion

    #region AchievementRequirementResource Overrides

    /// <inheritdoc/>
    public override IAchievementProgress GetInitialProgressState()
        => new IncrementalProgress()
        {
            RequirementId = Id,
            CurrentValue = _initivalValue,
            TargetValue = _completionValue
        };

    /// <inheritdoc/>
    public override IAchievementProgress RestoreProgress(IAchievementProgress savedProgress)
        => savedProgress is IncrementalProgress progress
            ? progress with { TargetValue = _completionValue }
            : GetInitialProgressState();

    /// <inheritdoc/>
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
