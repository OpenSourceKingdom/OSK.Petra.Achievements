using System;
using System.Collections.Generic;

namespace OSK.Petra.Achievements.Models;

public class AchievementProgressionState
{
    public Guid AchievementId { get; set; }

    public bool Unlocked { get; set; }

    public DateTimeOffset? CompletedTime { get; set; }

    public Dictionary<Guid, IAchievementProgress> Progressions { get; set; }
}
