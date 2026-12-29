using System;

namespace OSK.Petra.Achievements.Models;

public interface IAchievementProgress
{
    Guid RequirementId { get; }

    bool IsComplete { get; }
    
    float GetProgressionPercentage(int decimals = 2);
}
