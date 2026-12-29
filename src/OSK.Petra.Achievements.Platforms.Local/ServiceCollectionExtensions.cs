using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using OSK.Petra.Achievements.Platforms.Local.Options;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Platforms.Local;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection UseLocalAchievementProvider(this IServiceCollection services)
        => UseLocalAchievementProvider(services, _ => { });

    public static IServiceCollection UseLocalAchievementProvider(this IServiceCollection services, Action<LocalAchievementPlatformOptions> options)
    {
        if (options is null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        services.Configure(options);
        services.TryAddTransient<IAchievementPlatform, LocalAchievementPlatform>();
        services.TryAddTransient<IAchievementProgresssRepository, LocalAchievementProgressRepository>();

        return services;
    }
}
