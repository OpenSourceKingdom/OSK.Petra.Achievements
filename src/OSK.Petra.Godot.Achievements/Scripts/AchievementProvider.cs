using Godot;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Godot.Achievements.Data.Achievements;

namespace OSK.Petra.Godot.Achievements.Scripts;

/// <summary>
/// Provides the achievements that are configured in the inspector.
/// </summary>
[GlobalClass]
public partial class AchievementProvider : Node, IAchievementProvider
{
    #region Variables

    [Export]
    private AchievementInformationResource _achievementInformation;

    #endregion

    #region IAchievementProvider

    /// <inheritdoc/>
    public Task<PaginatedOutput<IAchievement>> GetAchievementsAsync(long skip = 0, long take = 100, CancellationToken cancellationToken = default)
    {
        var achievements = _achievementInformation.Achievements;

        return Task.FromResult(Out.Page(achievements.Skip((int)skip).Take((int)take).Cast<IAchievement>(), skip, take, achievements.Length));
    }

    #endregion
}
