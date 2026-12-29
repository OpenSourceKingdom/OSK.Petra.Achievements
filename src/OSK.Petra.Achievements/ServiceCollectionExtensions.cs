using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IAchievementService"/> and a default <see cref="IAchievementProgressRepository"/>.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The default repository only keeps progress in memory, so it's lost when the game closes. Register your own to store it.</item>
    /// <item>An <see cref="IAchievementProvider"/> and logging must also be registered. The service is a singleton, so the provider and repository should be as well.</item>
    /// </list>
    /// </remarks>
    public static IServiceCollection AddAchievements(this IServiceCollection services)
    {
        services.TryAddSingleton<IAchievementService, AchievementService>();
        services.TryAddSingleton<IAchievementProgressRepository, InMemoryAchievementProgressRepository>();

        return services;
    }
}
