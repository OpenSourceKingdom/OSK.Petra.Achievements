using Godot;
using System;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// The base for requirements that are configured in the inspector.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Extend <see cref="AchievementRequirementResource{TProgressEvent, TProgress}"/> instead for requirements with a single type of event and progress.</item>
/// </list>
/// </remarks>
[Tool]
[GlobalClass]
public abstract partial class AchievementRequirementResource : Resource, IAchievementRequirement
{
    #region Variables

    [Export]
    private string _id;

    private Guid _requirementId;

    #endregion

    #region IAchievementRequirement

    /// <inheritdoc/>
    public Guid Id
    {
        get
        {
            if (_requirementId == Guid.Empty)
            {
                Initialize();
            }

            return _requirementId;
        }
    }

    /// <inheritdoc/>
    public abstract IAchievementProgress GetInitialProgressState();

    /// <inheritdoc/>
    public virtual IAchievementProgress RestoreProgress(IAchievementProgress savedProgress) => savedProgress;

    /// <inheritdoc/>
    public abstract bool CanProcess(IAchievementProgressEvent progressEvent);

    /// <inheritdoc/>
    public abstract void ProcessEvent(AchievementProgressionContext context);

    #endregion

    #region Constructors

    /// <summary>
    /// Creates a requirement, with a new id if it doesn't have one.
    /// </summary>
    public AchievementRequirementResource()
    {
        CallDeferred(nameof(Initialize));
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Prepares the requirement after Godot has loaded it. Call the base method when overriding this, because it sets the id.
    /// </summary>
    protected virtual void Initialize()
    {
        if (string.IsNullOrWhiteSpace(_id))
        {
            _id = Guid.NewGuid().ToString();
            GD.Print($"Initializing new Godot Achievement Requirement Resource with Id: {_id}");
        }

        _requirementId = Guid.Parse(_id);
    }

    #endregion
}
