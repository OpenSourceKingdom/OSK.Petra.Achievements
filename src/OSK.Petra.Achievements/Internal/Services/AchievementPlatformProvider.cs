using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Options;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Internal.Services;

internal partial class AchievementPlatformProvider(IEnumerable<IAchievementPlatformDescriptor> descriptors, IServiceProvider services,
    IOptions<AchievementOptions> options, ILogger<AchievementPlatformProvider> logger) : IAchievementPlatformProvider, IDisposable
{
    #region Variables

    private readonly object _platformLock = new();
    private IAchievementPlatform? _platform;

    #endregion

    #region IAchievementPlatformProvider

    public IAchievementPlatform? GetPlatform(string playerId)
    {
        if (options.Value.Platform is not { } platformName)
        {
            return null;
        }

        lock (_platformLock)
        {
            return _platform ??= CreatePlatform(platformName);
        }
    }

    #endregion

    #region IDisposable

    // The service provider doesn't know about the platform, because it isn't registered itself
    public void Dispose()
        => (_platform as IDisposable)?.Dispose();

    #endregion

    #region Helpers

    private IAchievementPlatform? CreatePlatform(AchievementPlatformName platformName)
    {
        var descriptor = descriptors.LastOrDefault(platformDescriptor => platformDescriptor.PlatformName == platformName);
        if (descriptor is null)
        {
            LogPlatformNotRegisteredError(logger, platformName);
            return null;
        }

        try
        {
            // Only the chosen platform's type is used, because the others may not be able to load on this device
            return (IAchievementPlatform)ActivatorUtilities.CreateInstance(services, descriptor.AchievementPlatformType);
        }
        catch (Exception exception)
        {
            // A platform can fail in any way, such as a missing native library, and the game should still work without it
            LogPlatformCreationFailedError(logger, exception, platformName);
            return null;
        }
    }

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, level: LogLevel.Error, "The achievement platform {platformName} is not registered, so achievements are only saved locally.")]
    private static partial void LogPlatformNotRegisteredError(ILogger logger, AchievementPlatformName platformName);

    [LoggerMessage(eventId: 2, level: LogLevel.Error, "The achievement platform {platformName} could not be created, so achievements are only saved locally.")]
    private static partial void LogPlatformCreationFailedError(ILogger logger, Exception exception, AchievementPlatformName platformName);

    #endregion
}
