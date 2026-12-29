using Microsoft.Extensions.DependencyInjection;
using OSK.Messages.Abstractions;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Connects achievements to the message bus.
/// </summary>
public static class MessageBusBuilderExtensions
{
    /// <summary>
    /// Tracks every <see cref="IAchievementProgressEvent"/> that's sent over the message bus.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The achievement system and the message bus have to be registered separately.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the handler to.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddAchievementEventHandlers(this IServiceCollection services)
    {
        services.AddMessageRecipient<AchievementEventHandler>();

        return services;
    }
}
