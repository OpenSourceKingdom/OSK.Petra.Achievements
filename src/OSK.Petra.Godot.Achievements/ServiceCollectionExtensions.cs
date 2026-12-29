using Microsoft.Extensions.DependencyInjection;
using OSK.Petra.Achievements;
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
}
