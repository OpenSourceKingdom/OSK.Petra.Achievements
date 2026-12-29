using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// The platform couldn't be updated. The state is saved locally, and it's tried again later.
/// </summary>
public class AchievementSyncFailedEvent(AchievementStatePair statePair, Output output): AchievementSystemEvent(statePair)
{
    /// <summary>
    /// The error from the platform.
    /// </summary>
    public Output Output => output;
}
