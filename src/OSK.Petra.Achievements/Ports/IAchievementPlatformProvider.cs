using OSK.Operations.Outputs.Models;
using System.Threading;
using System.Threading.Tasks;

namespace OSK.Petra.Achievements.Ports;

public interface IAchievementPlatformProvider
{
    Task<Output<IAchievementPlatform>> GetPlatformAsync(CancellationToken cancellationToken = default);
}
