using System;
using System.Collections.Generic;

namespace OSK.Petra.Achievements.Platforms.Local.Internal.Documents;

internal class AchievementDocument
{
    public bool Unlocked { get; set; }

    public DateTimeOffset? CompletedTime { get; set; }

    public bool IsSyncPending { get; set; }

    public Dictionary<Guid, ProgressDocument> Progressions { get; set; } = [];
}
