namespace OSK.Petra.Achievements.Models;

/// <summary>
/// When the progress made in a session counts towards an achievement.
/// </summary>
public enum AchievementSessionCompletionBehavior
{
    /// <summary>
    /// As soon as it's made, however the session ends.
    /// </summary>
    Immediate,

    /// <summary>
    /// Only when the session ends with <see cref="AchievementSessionResult.Succeeded"/>.
    /// </summary>
    OnSuccess,

    /// <summary>
    /// Only when the session ends with <see cref="AchievementSessionResult.Failed"/>.
    /// </summary>
    OnFailure,

    /// <summary>
    /// When the session ends with <see cref="AchievementSessionResult.Succeeded"/> or <see cref="AchievementSessionResult.Failed"/>, but not when it's abandoned.
    /// </summary>
    OnFinished
}
