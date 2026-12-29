using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Internal;

internal record AchievementChange(AchievementEntry Entry, AchievementProgressionState State, bool ShouldSave);
