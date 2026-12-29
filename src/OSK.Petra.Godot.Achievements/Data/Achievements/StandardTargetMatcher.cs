using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[GlobalClass]
[Tool]
public partial class StandardTargetMatcher: AchievementTargetMatcher
{
    #region Variables

    [Export]
    private string[] _expectedTags;

    [Export]
    private Resource[] _expectedTargets;

    private HashSet<Guid> _idLookup;
    private HashSet<string> _tagLookup;

    #endregion

    #region Godot Overrides

    public StandardTargetMatcher()
    {
        CallDeferred(nameof(Initialize));
    }

    #endregion

    #region AchievementTargetMatcher Overrides

    public override bool MatchesTarget(IAchievementTarget target)
    {
        if (target is null)
        {
            return false;
        }

        return _idLookup.Contains(target.Id) || target.AchievementTags.Any(tag => _tagLookup.Contains(tag));
    }

    #endregion

    #region Helpers

    private void Initialize()
    {
        _tagLookup = _expectedTags?.Where(tag => !string.IsNullOrWhiteSpace(tag)).ToHashSet() ?? [];
        _idLookup = _expectedTargets?.OfType<IAchievementTargetDescriptor>().Select(target => target.Id).ToHashSet() ?? [];
    }

    #endregion
}
