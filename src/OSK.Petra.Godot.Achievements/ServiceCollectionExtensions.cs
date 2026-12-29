using Godot;
using Microsoft.Extensions.DependencyInjection;
using System;
using OSK.Petra.Achievements;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Options;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Godot.Achievements.Scripts;
using OSK.Petra.Godot.Logging;

namespace OSK.Petra.Godot.Achievements;

/// <summary>
/// Registers the achievement system for Godot.
/// </summary>
public static class ServiceCollectionExtensions
{
    #region Api

    /// <summary>
    /// Registers the achievement system and Godot logging, and chooses the platform that the game is running on.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Android uses Google Play and iOS uses Apple Game Center. Steam is used if the export preset has the custom feature "steam", because the operating system doesn't tell which store a desktop game is from.</item>
    /// <item>Set <see cref="AchievementOptions.Platform"/> to use another platform, or null for none. Custom features aren't available in the editor, so this is also how to use Steam there.</item>
    /// <item>Each platform must also be registered with <see cref="OSK.Petra.Achievements.ServiceCollectionExtensions.AddAchievementPlatform{TDescriptor}"/>.</item>
    /// <item>An <see cref="IAchievementDefinitionProvider"/> must also be registered. The other overload does that for you.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="configure">Changes the options after the platform is chosen.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddGodotAchievementSystem(this IServiceCollection services, Action<AchievementOptions> configure = null)
    {
        services.AddGodotLogging();
        services.AddAchievementSystem(options =>
        {
            options.Platform = GetPlatformName();
            configure?.Invoke(options);
        });

        return services;
    }

    /// <summary>
    /// Registers the achievement system along with the node that provides the achievements.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The platform is chosen in the same way as <see cref="AddGodotAchievementSystem(IServiceCollection, Action{AchievementOptions})"/>.</item>
    /// </list>
    /// </remarks>
    /// <param name="services">The service collection to add the services to.</param>
    /// <param name="definitionProvider">The node with the game's achievements.</param>
    /// <param name="configure">Changes the options after the platform is chosen.</param>
    /// <returns>The same service collection, for chaining.</returns>
    public static IServiceCollection AddGodotAchievementSystem(this IServiceCollection services, AchievementDefinitionProvider definitionProvider, Action<AchievementOptions> configure = null)
    {
        services.AddSingleton<IAchievementDefinitionProvider>(definitionProvider);

        return services.AddGodotAchievementSystem(configure);
    }

    #endregion

    #region Helpers

    private static AchievementPlatformName? GetPlatformName()
    {
        if (OS.HasFeature("steam"))
        {
            return AchievementPlatformName.Steam;
        }
        if (OS.HasFeature("android"))
        {
            return AchievementPlatformName.GooglePlay;
        }
        if (OS.HasFeature("ios"))
        {
            return AchievementPlatformName.AppleGameCenter;
        }

        return null;
    }

    #endregion
}
