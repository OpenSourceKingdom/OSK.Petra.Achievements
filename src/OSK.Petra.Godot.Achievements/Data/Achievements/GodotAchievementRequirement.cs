using Godot;
using System;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[Tool]
[GlobalClass]
public abstract partial class GodotAchievementRequirement : Resource, IAchievementRequirement
{
    #region Variables

    [Export]
    private string _id;

    private Guid _requirementId;

    #endregion

    #region IAchievementRequirement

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

    public abstract IAchievementProgress GetInitialProgressState();

    public virtual IAchievementProgress RestoreProgress(IAchievementProgress savedProgress) => savedProgress;

    public abstract bool CanProcess(IAchievementProgressEvent progressEvent);

    public abstract void ProcessEvent(AchievementProgressionContext context);

    #endregion

    #region Constructors

    public GodotAchievementRequirement()
    {
        CallDeferred(nameof(Initialize));
    }

    #endregion

    #region Helpers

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
