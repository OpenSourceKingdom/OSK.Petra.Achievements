using System;

namespace OSK.Petra.Achievements.Events;

public interface IAchievementTarget
{
    Guid Id { get; }

    string[] AchievementTags { get; }
}
