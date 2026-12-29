using System;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

public class AchievementCompletedEvent(IAchievement achievement, DateTimeOffset completedTime): AchievementSystemEvent(achievement)
{
    public DateTimeOffset CompletedTime => completedTime;
}
