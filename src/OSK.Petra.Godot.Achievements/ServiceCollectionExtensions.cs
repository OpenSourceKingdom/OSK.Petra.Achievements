using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Achievements;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Godot.Achievements.Scripts;
using OSK.Petra.Godot.Logging;

namespace OSK.Petra.Godot.Achievements;

/// <summary>
/// Registers the achievement system for Godot.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the achievement system and Godot logging.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>An <see cref="IAchievementProvider"/> must also be registered. The other overload does that for you.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the services to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddGodotAchievementSystem(this IServiceCollection services)
    {
        services.AddGodotLogging();
        services.AddAchievementSystem();

        return services;
    }

    /// <summary>
    /// Registers the achievement services along with the nodes that provide the achievements and platforms.
    /// </summary>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="achievementProvider">The node with the game's achievements.</param>
    /// <param name="platformProvider">The node with the game's platforms, or null to use a registered <see cref="IAchievementPlatform"/> if there is one.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddGodotAchievementSystem(this IServiceCollection services, AchievementProvider achievementProvider, AchievementPlatformProvider platformProvider = null)
    {
        services.AddSingleton<IAchievementProvider>(achievementProvider);
        if (platformProvider is not null)
        {
            services.AddSingleton<IAchievementPlatformProvider>(platformProvider);
        }

        return services.AddGodotAchievementSystem();
    }
}
