using Godot;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[Tool]
public abstract partial class GodotAchievementRequirement<TProgressEvent, TProgress> : GodotAchievementRequirement
    where TProgressEvent : IAchievementProgressEvent
    where TProgress : IAchievementProgress
{
    #region GodotAchievementRequirement Overrides

    public override bool CanProcess(IAchievementProgressEvent progressEvent)
     => progressEvent is TProgressEvent;

    public override void ProcessEvent(AchievementProgressionContext context)
    {
        if (context.AchievementEvent is TProgressEvent progressEvent && context.TryGetProgress(Id, out var currentProgress) && currentProgress is TProgress progress)
        {
            ProcessRequirement(context, progressEvent, progress);
        }
    }

    #endregion

    #region Helpers

    protected abstract void ProcessRequirement(AchievementProgressionContext context, TProgressEvent progressEvent, TProgress currentProgress);

    #endregion
}
