using OSK.Operations.Outputs.Models;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Ports;

/// <summary>
/// Provides the achievements that are configured for the game.
/// </summary>
public interface IAchievementProvider
{
    Task<PaginatedOutput<IAchievement>> GetAchievementsAsync(long skip = 0, long take = 100, CancellationToken cancellationToken = default);
}
