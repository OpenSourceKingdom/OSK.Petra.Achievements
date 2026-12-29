using OSK.Operations.Outputs.Models;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Ports;

public interface IAchievementService
{
    ValueTask<Output> ProcessEventAsync(IAchievementProgressEvent achievementEvent, CancellationToken cancellationToken = default);
}
