using System.Collections.Generic;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// The platform couldn't be updated. The progress is saved locally, and it's tried again later.
/// </summary>
public class AchievementSyncFailedEvent(IReadOnlyCollection<AchievementStatePair> achievements, Output output): IAchievementSystemEvent
{
    /// <summary>
    /// The achievements that are sent again later, with the player's progress.
    /// </summary>
    public IReadOnlyCollection<AchievementStatePair> Achievements => achievements;

    /// <summary>
    /// The error from the platform.
    /// </summary>
    public Output Output => output;
}
