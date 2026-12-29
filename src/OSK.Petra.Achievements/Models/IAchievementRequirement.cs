using System;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// Something a player has to do to complete an achievement.
/// </summary>
public interface IAchievementRequirement
{
    /// <summary>
    /// Identifies the requirement in saved progress, so it can't change once the game is released.
    /// </summary>
    Guid Id { get; }

    /// <summary>
    /// Whether the requirement is interested in a type of event.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>## <param name="progressEvent">What happened in the game.</param></item>
    /// <item><returns>True to have <see cref="ProcessEvent"/> called with the event.</returns></item>
    /// </list>
    /// </remarks>
    bool CanProcess(IAchievementProgressEvent progressEvent);

    /// <summary>
    /// Updates the progress for an event, with <see cref="AchievementProgressionContext.SetProgress"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Don't set any progress if the event doesn't count.</item>
    /// <item>Don't keep progress in the requirement itself, because it's shared between players.</item>
    /// </list>
    /// </remarks>
    /// <param name="context">The event and the current progress.</param>
    void ProcessEvent(AchievementProgressionContext context);

    /// <summary>
    /// Gets the progress that a new player starts with.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>## <returns>The starting progress, which doesn't have to be zero.</returns></item>
    /// </list>
    /// </remarks>
    IAchievementProgress GetInitialProgressState();

    /// <summary>
    /// Brings saved progress up to date with this requirement, such as when its target was changed in an update.
    /// </summary>
    /// <param name="savedProgress">The progress that was saved for this requirement.</param>
    /// <returns>The progress to continue from.</returns>
    IAchievementProgress RestoreProgress(IAchievementProgress savedProgress) => savedProgress;
}
