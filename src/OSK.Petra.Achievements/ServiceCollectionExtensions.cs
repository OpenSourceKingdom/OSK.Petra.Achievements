using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements;

/// <summary>
/// Registers the achievement system.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IAchievementSystem"/> and a default <see cref="IAchievementProgressRepository"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The default repository only keeps progress in memory, so it's lost when the game closes. Register your own to store it.</item>
    /// <item>An <see cref="IAchievementProvider"/> and logging must also be registered. The system is a singleton, so the provider, repository and platform should be as well.</item>
    /// <item>To send achievements to a platform, register an <see cref="IAchievementPlatform"/>. To choose one for each player, register an <see cref="IAchievementPlatformProvider"/>.</item>
    /// </list>
    /// </remarks>
    public static IServiceCollection AddAchievementSystem(this IServiceCollection services)
    {
        services.TryAddSingleton<IAchievementSystem, AchievementSystem>();
        services.TryAddSingleton<IAchievementProgressRepository, InMemoryAchievementProgressRepository>();
        services.TryAddSingleton<IAchievementPlatformProvider, AchievementPlatformProvider>();

        return services;
    }
}
