using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Achievements;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Godot.Achievements.Scripts;
using OSK.Petra.Godot.Logging;

namespace OSK.Petra.Godot.Achievements;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddGodotAchievements(this IServiceCollection services)
    {
        services.AddGodotLogging();
        services.AddAchievements();

        return services;
    }

    /// <summary>
    /// Registers the achievement services along with the nodes that provide the achievements and platforms.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="achievementProvider">The node with the game's achievements.</param>
    /// <param name="platformProvider">The node with the game's platforms, or null to use a registered <see cref="IAchievementPlatform"/> if there is one.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddGodotAchievements(this IServiceCollection services, GodotAchievementProvider achievementProvider, GodotAchievementPlatformProvider platformProvider = null)
    {
        services.AddSingleton<IAchievementProvider>(achievementProvider);
        if (platformProvider is not null)
        {
            services.AddSingleton<IAchievementPlatformProvider>(platformProvider);
        }

        return services.AddGodotAchievements();
    }
}
