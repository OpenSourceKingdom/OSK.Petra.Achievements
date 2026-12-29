using System;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Models;

public interface IAchievementRequirement
{
    Guid Id { get; }

    bool CanProcess(IAchievementProgressEvent progressEvent);

    void ProcessEvent(AchievementProgressionContext context);

    IAchievementProgress GetInitialProgressState();
}
