using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// Gives a requirement the event to process and the progress to update.
/// </summary>
public class AchievementProgressionContext(IAchievementProgressEvent achievementEvent, IServiceProvider services)
{
    #region Variables

    /// <summary>
    /// What happened in the game.
    /// </summary>
    public IAchievementProgressEvent AchievementEvent => achievementEvent;

    /// <summary>
    /// The game's services, for requirements that need more than the event.
    /// </summary>
    public IServiceProvider EventServices => services;

    internal Dictionary<Guid, IAchievementProgress> AchievementProgresses { get; } = [];

    #endregion

    #region Api

    /// <summary>
    /// Gets the current progress of a requirement.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>## <param name="requirementId">The requirement, which must belong to the achievement being updated.</param></item>
    /// <item><param name="progress">The progress, if it was found.</param></item>
    /// <item><returns>Whether the requirement was found.</returns></item>
    /// </list>
    /// </remarks>
    public bool TryGetProgress(Guid requirementId, [NotNullWhen(true)] out IAchievementProgress? progress)
        => AchievementProgresses.TryGetValue(requirementId, out progress);

    /// <summary>
    /// Replaces the progress of a requirement.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>Requirements that don't belong to the achievement being updated are ignored.</item>
    /// </list>
    /// </remarks>
    /// <param name="requirementId">The requirement to update.</param>
    /// <param name="progress">The new progress. Create a new object instead of changing the current one.</param>
    /// <exception cref="ArgumentNullException">The progress is null.</exception>
    public void SetProgress(Guid requirementId, IAchievementProgress progress)
    {
        if (progress is null)
        {
            throw new ArgumentNullException(nameof(progress));
        }

        if (AchievementProgresses.TryGetValue(requirementId, out _))
        {
            AchievementProgresses[requirementId] = progress;
        }
    }

    #endregion
}
