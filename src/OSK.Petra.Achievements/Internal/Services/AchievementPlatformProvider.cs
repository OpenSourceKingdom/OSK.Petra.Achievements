using Microsoft.Extensions.Logging;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Internal.Services;

internal partial class AchievementPlatformProvider(ILogger<AchievementPlatformProvider> logger, IAchievementPlatform platform = null) : IAchievementPlatformProvider
{
    #region IAchievementPlatformProvider

    public async Task<Output<IAchievementPlatform>> GetPlatformAsync(CancellationToken cancellationToken = default)
    {
        if (platform is null)
        {
            LogAchievementPlatformNotSetWarning(logger);
            return Out.InvalidRequest<IAchievementPlatform>("No platform set");
        }

        var initializeOutput = await platform.InitializeAsync(cancellationToken);
        if (initializeOutput.IsSuccessful)
        {
            return Out.Success(platform);
        }

        LogAchievementPlatformInitializationError(logger, platform.Name, initializeOutput.GetErrorString());
        return initializeOutput.As<IAchievementPlatform>();
    }

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, level: LogLevel.Warning, "No achievement provider was set, falling back to default local platform.")]
    private static partial void LogAchievementPlatformNotSetWarning(ILogger logger);

    [LoggerMessage(eventId: 2, level: LogLevel.Error, "There was an issue attempting to initialize the achievement platform {platformName}, falling back to default local platform. Error: {error}")]
    private static partial void LogAchievementPlatformInitializationError(ILogger logger, AchievementPlatformName platformName, string error);

    #endregion
}
