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
public partial class AchievementDefinitionProvider : Node, IAchievementDefinitionProvider
{
    #region Variables

    [Export]
    private AchievementInformationResource _achievementInformation;

    #endregion

    #region IAchievementDefinitionProvider

    /// <inheritdoc/>
    public Task<PaginatedOutput<IAchievementDefinition>> GetDefinitionsAsync(long skip = 0, long take = 100, CancellationToken cancellationToken = default)
    {
        var achievements = _achievementInformation.Achievements;

        return Task.FromResult(Out.Page(achievements.Skip((int)skip).Take((int)take).Cast<IAchievementDefinition>(), skip, take, achievements.Length));
    }

    #endregion
}
