using System;
using System.Collections.Generic;

namespace OSK.Petra.Achievements.Platforms.Local.Internal.Documents;

internal class PlayerDocument
{
    // The file name can't be turned back into the player id, so this shows whose file it is
    public string PlayerId { get; set; } = string.Empty;

    public Dictionary<Guid, AchievementDocument> Achievements { get; set; } = [];
}
