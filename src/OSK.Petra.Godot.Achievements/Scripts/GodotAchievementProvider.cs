using Godot;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Godot.Achievements.Data.Achievements;

namespace OSK.Petra.Godot.Achievements.Scripts;

public partial class GodotAchievementProvider : Node, IAchievementProvider
{
    #region Variables

    [Export]
    private GodotAchievementInformation _achievementInformation;

    private readonly Dictionary<Guid, GodotAchievement> _achievementLookup = [];
    private readonly Dictionary<Type, ICollection<Guid>> _achievementEventTypeIdLookup = [];

    #endregion

    #region Godot Overrides

    public override void _Ready()
    {
        _achievementEventTypeIdLookup.Clear();
        _achievementLookup.Clear();
        foreach (var achievement in _achievementInformation.Achievements)
        {
            _achievementLookup[achievement.Id] = achievement;
        }
    }

    #endregion

    #region IAchievementProvider

    public Task<PaginatedOutput<IAchievement>> GetAchievementsAsync(long skip = 0, long take = 100, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(Out.Page(_achievementLookup.Values.Skip((int)skip).Take((int)take).Cast<IAchievement>(), skip, take, _achievementLookup.Count));
    }

    public Task<PaginatedOutput<IAchievement>> GetAchievementsByEventAsync(IAchievementProgressEvent achievementEvent, long skip = 0, long take = 100, CancellationToken cancellationToken = default)
    {
        if (!_achievementEventTypeIdLookup.TryGetValue(achievementEvent.GetType(), out var achievementIds))
        {
            achievementIds = [.. _achievementLookup.Values.Where(achievement => achievement.Requirements.Any(requirement => requirement.CanProcess(achievementEvent))).Select(achievement => achievement.Id)];
            _achievementEventTypeIdLookup[achievementEvent.GetType()] = achievementIds;
        }

        return Task.FromResult(Out.Page(achievementIds.Skip((int)skip).Take((int)take).Select(id => (IAchievement)_achievementLookup[id]), skip, take, achievementIds.Count));
    }

    public Task<PaginatedOutput<IAchievement>> GetAchievementsByParentAsync(Guid parentAchievementId, long skip = 0, long take = 100, CancellationToken cancellationToken = default)
    {
        var achievements = _achievementLookup.Values.Where(achievement => achievement.PrerequisiteAchievementIds.Contains(parentAchievementId));

        return Task.FromResult(Out.Page(achievements.Skip((int)skip).Take((int)take).Cast<IAchievement>(), skip, take, achievements.Count()));
    }

    public Task<Output<IAchievement>> GetAsync(Guid achievementId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_achievementLookup.TryGetValue(achievementId, out var achievement)
            ? Out.Success((IAchievement)achievement)
            : Out.DataNotFound<IAchievement>($"Achievement with id {achievementId} not found."));
    }

    #endregion
}