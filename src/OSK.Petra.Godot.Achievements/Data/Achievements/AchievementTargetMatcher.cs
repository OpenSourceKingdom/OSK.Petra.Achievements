using Godot;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// Decides which targets count towards a requirement. Extend this for rules that <see cref="StandardTargetMatcher"/> doesn't cover.
/// </summary>
[GlobalClass]
[Tool]
public abstract partial class AchievementTargetMatcher: Resource
{
    #region Api

    /// <summary>
    /// Whether a target counts.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>## <param name="target">What the event happened to.</param></item>
    /// </list>
    /// </remarks>
    public abstract bool MatchesTarget(IAchievementTarget target);

    #endregion
}
