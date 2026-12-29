using OSK.Operations.Outputs.Models;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Ports;

public interface IAchievementSessionHandler: IDisposable
{
    event Action<IAchievementSystemEvent> OnAchievementEvent;

    Task<PaginatedOutput<AchievementStatePair>> GetAchievementDetailsByEventAsync(IAchievementProgressEvent achievementEvent, long skip = 0, long take = 100, CancellationToken cancellationToken = default);

    Task<Output<AchievementProgressionState>> UpdateProgressAsync(Guid achievementId, IEnumerable<IAchievementProgress> progresses, CancellationToken cancellationToken = default);

    Task<Output> EndSessionAsync(bool? successful, CancellationToken cancellationToken = default);
}
