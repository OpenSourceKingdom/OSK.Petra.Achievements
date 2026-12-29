using Godot;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[GlobalClass]
[Tool]
public abstract partial class AchievementTargetMatcher: Resource
{
    #region Api

    public abstract bool MatchesTarget(IAchievementTarget target);

    #endregion
}
