using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Models;

public class AchievementProgressionContext(IAchievementProgressEvent achievementEvent, IServiceProvider services)
{
    #region Variables

    public IAchievementProgressEvent AchievementEvent => achievementEvent;

    public IServiceProvider EventServices => services;

    internal Dictionary<Guid, IAchievementProgress> AchievementProgresses { get; } = [];

    #endregion

    #region Api

    public bool TryGetProgress(Guid requirementId, [NotNullWhen(true)] out IAchievementProgress? progress)
        => AchievementProgresses.TryGetValue(requirementId, out progress);

    public void SetProgress(Guid requirementId, IAchievementProgress progress)
    {
        if (progress is null)
        {
            throw new ArgumentNullException(nameof(progress));
        }

        if (AchievementProgresses.TryGetValue(requirementId, out _))
        {
            AchievementProgresses[requirementId] = progress;
        }
    }

    #endregion
}
