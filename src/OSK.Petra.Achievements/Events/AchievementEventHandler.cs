using Microsoft.Extensions.DependencyInjection;
using OSK.Messages.Abstractions;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Events;

public class AchievementEventHandler : MessageRecipient<IAchievementProgressEvent>
{
    #region MessageRecipient

    protected override async Task ReceiveAsync(MessageContext context, IAchievementProgressEvent message)
    {
        var service = context.Services.GetRequiredService<IAchievementService>();
        await service.ProcessEventAsync(message);
    }

    #endregion


}
