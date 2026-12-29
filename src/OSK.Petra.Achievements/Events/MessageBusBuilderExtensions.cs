using Microsoft.Extensions.DependencyInjection;
using OSK.Messages.Abstractions;

namespace OSK.Petra.Achievements.Events;

public static class MessageBusBuilderExtensions
{
    public static IServiceCollection AddAchievementEventHandlers(this IServiceCollection services)
    {
        services.AddMessageRecipient<AchievementEventHandler>();

        return services;
    }
}
