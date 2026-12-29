using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Diagnostics.CodeAnalysis;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Options;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Achievements.Models;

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
    /// <item>The default repository only keeps progress in memory, so it's lost when the game closes, and a warning is logged. Register your own to store it.</item>
    /// <item>An <see cref="IAchievementDefinitionProvider"/> and logging must also be registered. The system is a singleton, so the provider and repository should be as well.</item>
    /// <item>To send achievements to a platform, set <see cref="AchievementOptions.Platform"/> and register it with <see cref="AddAchievementPlatform{TDescriptor}"/>. To choose one for each player, register an <see cref="IAchievementPlatformProvider"/>.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="configure">Sets the options, such as the platform that the game is running on.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddAchievementSystem(this IServiceCollection services, Action<AchievementOptions>? configure = null)
    {
        services.AddOptions<AchievementOptions>();
        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.TryAddSingleton<IAchievementSystem, AchievementSystem>();
        services.TryAddSingleton<IAchievementProgressRepository, InMemoryAchievementProgressRepository>();
        services.TryAddSingleton<IAchievementPlatformProvider, AchievementPlatformProvider>();

        return services;
    }

    /// <summary>
    /// Registers a platform that's used when <see cref="AchievementOptions.Platform"/> is set to its name.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Every platform that the game supports can be registered. Only the chosen one is created, so the others don't have to work on the device.</item>
    /// <item>The platform is created once and shared by every player. It's disposed with the services if it implements <see cref="IDisposable"/>.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the platform to.</param>
    /// <typeparam name="TDescriptor">Describes the platform.</typeparam>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddAchievementPlatform<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDescriptor>(this IServiceCollection services)
        where TDescriptor : class, IAchievementPlatformDescriptor
    {
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IAchievementPlatformDescriptor, TDescriptor>());

        return services;
    }
}
