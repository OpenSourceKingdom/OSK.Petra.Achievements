using Godot;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// The base for requirements that use one type of event and progress.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>## <typeparam name="TProgressEvent">The events that can count.</typeparam></item>
/// <item><typeparam name="TProgress">The progress that's saved.</typeparam></item>
/// </list>
/// </remarks>
[Tool]
public abstract partial class AchievementRequirementResource<TProgressEvent, TProgress> : AchievementRequirementResource
    where TProgressEvent : IAchievementProgressEvent
    where TProgress : IAchievementProgress
{
    #region AchievementRequirementResource Overrides

    /// <inheritdoc/>
    public override bool CanProcess(IAchievementProgressEvent progressEvent)
     => progressEvent is TProgressEvent;

    /// <inheritdoc/>
    public override void ProcessEvent(AchievementProgressionContext context)
    {
        if (context.AchievementEvent is TProgressEvent progressEvent && context.TryGetProgress(Id, out var currentProgress) && currentProgress is TProgress progress)
        {
            ProcessRequirement(context, progressEvent, progress);
        }
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Updates the progress for an event, with <see cref="AchievementProgressionContext.SetProgress"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>## <param name="context">Used to set the new progress.</param></item>
    /// <item><param name="progressEvent">What happened in the game.</param></item>
    /// <item><param name="currentProgress">The progress before the event.</param></item>
    /// </list>
    /// </remarks>
    protected abstract void ProcessRequirement(AchievementProgressionContext context, TProgressEvent progressEvent, TProgress currentProgress);

    #endregion
}
