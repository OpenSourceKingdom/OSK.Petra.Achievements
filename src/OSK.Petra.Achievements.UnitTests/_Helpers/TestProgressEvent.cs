using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.UnitTests._Helpers;

public class TestProgressEvent(string target = "enemy") : IAchievementProgressEvent
{
    public string Target => target;
}
