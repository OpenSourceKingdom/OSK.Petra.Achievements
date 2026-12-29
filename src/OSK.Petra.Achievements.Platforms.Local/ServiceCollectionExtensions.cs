using Microsoft.Extensions.DependencyInjection;
using OSK.Serialization.Json.SystemTextJson;
using OSK.Storage.Local;
using System;
using OSK.Petra.Achievements.Platforms.Local.Internal.Services;
using OSK.Petra.Achievements.Platforms.Local.Options;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Platforms.Local;

/// <summary>
/// Registers the local achievement storage.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Saves achievement progress to files, instead of only keeping it in memory.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>This can be called before or after the achievement system is added.</item>
    /// <item>Custom progress types have to be registered with <see cref="LocalAchievementOptions.AddProgressType{TProgress}"/>.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="directoryPath">The full path of the folder to save to. It's created if it doesn't exist.</param>
    /// <param name="configure">Configures how progress is saved.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddLocalAchievementStorage(this IServiceCollection services, string directoryPath, Action<LocalAchievementOptions>? configure = null)
    {
        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            throw new ArgumentException("A directory is required.", nameof(directoryPath));
        }

        services.AddLocalStorage();
        services.AddSystemTextJsonSerialization();
        services.Configure<LocalAchievementOptions>(options =>
        {
            options.DirectoryPath = directoryPath;
            configure?.Invoke(options);
        });
        services.AddSingleton<IAchievementProgressRepository, LocalAchievementProgressRepository>();

        return services;
    }
}
