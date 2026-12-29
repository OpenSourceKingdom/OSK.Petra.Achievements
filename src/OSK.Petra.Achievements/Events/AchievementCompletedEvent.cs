using System;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Events;

/// <summary>
/// Raised when a player completes an achievement.
/// </summary>
public class AchievementCompletedEvent(AchievementStatePair statePair, DateTimeOffset completedTime): AchievementSystemEvent(statePair)
{
    /// <summary>
    /// When the achievement was completed, in UTC.
    /// </summary>
    public DateTimeOffset CompletedTime => completedTime;
}
