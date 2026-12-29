using System;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Models;

public interface IAchievementRequirement
{
    Guid Id { get; }

    bool CanProcess(IAchievementProgressEvent progressEvent);

    void ProcessEvent(AchievementProgressionContext context);

    IAchievementProgress GetInitialProgressState();

    /// <summary>
    /// Brings saved progress up to date with this requirement, such as when its target was changed in an update.
    /// </summary>
    /// <param name="savedProgress">The progress that was saved for this requirement.</param>
    /// <returns>The progress to continue from.</returns>
    IAchievementProgress RestoreProgress(IAchievementProgress savedProgress) => savedProgress;
}
