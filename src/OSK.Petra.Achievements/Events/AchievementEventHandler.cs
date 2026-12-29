using Microsoft.Extensions.DependencyInjection;
using OSK.Messages.Abstractions;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Passes progress events from the message bus to the achievement system.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Each event counts for every active session. To update a single player, call <see cref="Models.IAchievementSession.ProcessEventAsync"/> instead.</item>
/// </list>
/// </remarks>
public class AchievementEventHandler : MessageRecipient<IAchievementProgressEvent>
{
    #region MessageRecipient

    /// <inheritdoc/>
    protected override async Task ReceiveAsync(MessageContext context, IAchievementProgressEvent message)
    {
        var system = context.Services.GetRequiredService<IAchievementSystem>();
        await system.ProcessEventAsync(message);
    }

    #endregion


}
