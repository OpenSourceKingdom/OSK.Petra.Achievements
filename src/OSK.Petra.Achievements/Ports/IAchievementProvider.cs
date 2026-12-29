using OSK.Operations.Outputs.Models;
using System;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Ports;

public interface IAchievementProvider
{
    Task<PaginatedOutput<IAchievement>> GetAchievementsAsync(long skip = 0, long take = 100, CancellationToken cancellationToken = default);

    Task<PaginatedOutput<IAchievement>> GetAchievementsByParentAsync(Guid parentAchievementId, long skip = 0, long take = 100, CancellationToken cancellationToken = default);

    Task<PaginatedOutput<IAchievement>> GetAchievementsByEventAsync(IAchievementProgressEvent achievementEvent, long skip = 0, long take = 100, CancellationToken cancellationToken = default);

    Task<Output<IAchievement>> GetAsync(Guid achievementId, CancellationToken cancellationToken = default);
}
