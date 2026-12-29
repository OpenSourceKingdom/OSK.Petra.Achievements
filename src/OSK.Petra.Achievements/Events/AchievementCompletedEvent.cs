using System;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public class AchievementCompletedEvent(AchievementStatePair statePair, DateTimeOffset completedTime): AchievementSystemEvent(statePair)
{
    public DateTimeOffset CompletedTime => completedTime;
}
