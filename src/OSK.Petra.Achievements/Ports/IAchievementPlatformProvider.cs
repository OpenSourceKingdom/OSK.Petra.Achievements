using OSK.Hexagonal.MetaData;

namespace OSK.Petra.Achievements.Ports;

/// <summary>
/// Chooses the platform that a player's achievements are sent to.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>By default, every player uses the platform from <see cref="Options.AchievementOptions.Platform"/>, or only saves locally if it isn't set.</item>
/// <item>If the game has several local players, register your own. Otherwise they all update the achievements of whoever is signed in to the platform.</item>
/// </list>
/// </remarks>
[HexagonalIntegration(HexagonalIntegrationType.LibraryProvided, HexagonalIntegrationType.ConsumerOptional, HexagonalIntegrationType.IntegrationOptional)]
public interface IAchievementPlatformProvider
{
    /// <summary>
    /// Gets the platform for a player.
    /// </summary>
    /// <param name="playerId">The player a session is being started for.</param>
    /// <returns>The platform, or null to only save the player's achievements locally.</returns>
    IAchievementPlatform? GetPlatform(string playerId);
}
