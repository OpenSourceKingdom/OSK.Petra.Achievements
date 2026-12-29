using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAchievements(this IServiceCollection services)
    {
        services.TryAddTransient<IAchievementService, AchievementService>();
        services.TryAddTransient<IAchievementPlatformProvider, AchievementPlatformProvider>();
        services.TryAddScoped<IAchievementSessionHandler, AchievementSessionHandler>();

        return services;
    }
}
