using OSK.Operations.Outputs.Models;
using System;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Ports;

public interface IAchievementProgresssRepository
{
    Task<Output<AchievementProgressionState>> GetProgressAsync(Guid achievementId, CancellationToken cancellationToken = default);

    Task<Output<AchievementProgressionState>> SaveProgressAsync(AchievementProgressionState progressionState, CancellationToken cancellationToken = default);
}
