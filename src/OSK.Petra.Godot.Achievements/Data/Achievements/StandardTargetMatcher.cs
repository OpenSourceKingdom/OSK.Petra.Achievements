using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Achievements.Events;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// Matches targets that are listed, or that have at least one of the listed tags.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Listed targets have to be resources that implement <see cref="IAchievementTargetDescriptor"/>. Any others are ignored.</item>
/// <item>Nothing matches if both lists are empty.</item>
/// </list>
/// </remarks>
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

    /// <summary>
    /// Creates a matcher.
    /// </summary>
    public StandardTargetMatcher()
    {
        CallDeferred(nameof(Initialize));
    }

    #endregion

    #region AchievementTargetMatcher Overrides

    /// <inheritdoc/>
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
