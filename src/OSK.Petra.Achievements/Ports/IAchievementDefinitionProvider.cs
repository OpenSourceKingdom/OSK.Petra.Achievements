using OSK.Hexagonal.MetaData;
using OSK.Operations.Outputs.Models;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Ports;

/// <summary>
/// Provides the achievements that are configured for the game.
/// </summary>
[HexagonalIntegration(HexagonalIntegrationType.ConsumerRequired)]
public interface IAchievementDefinitionProvider
{
    /// <summary>
    /// Gets a page of achievements.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Every page is loaded each time a session starts.</item>
    /// <item>Include achievements that aren't on every platform. The system leaves out the ones that the current platform doesn't have.</item>
    /// </list>
    /// </remarks>
    /// <param name="skip">The number of achievements to skip.</param>
    /// <param name="take">The most achievements to return.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The page, or an error that stops the session from starting.</returns>
    Task<PaginatedOutput<IAchievementDefinition>> GetDefinitionsAsync(long skip = 0, long take = 100, CancellationToken cancellationToken = default);
}
