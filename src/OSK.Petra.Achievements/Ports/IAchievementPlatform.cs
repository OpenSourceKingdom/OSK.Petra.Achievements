using OSK.Operations.Outputs.Models;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Ports;

public interface IAchievementPlatform
{
    AchievementPlatformName Name { get; }

    Task<Output> InitializeAsync(CancellationToken cancellationToken = default);

    Task<Output<AchievementProgressionState>> GetProgressAsync(IAchievement achievement, CancellationToken cancellationToken = default);

    Task<Output<AchievementProgressionState>> UpdateAchievementProgressAsync(IAchievement achievement, AchievementProgressionState progressionState, CancellationToken cancellationToken = default);

    Task<Output<AchievementProgressionState>> UnlockAchievementAsync(IAchievement achievement, CancellationToken cancellationToken = default);
}
