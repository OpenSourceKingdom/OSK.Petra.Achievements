using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

/// <summary>
/// An achievement that's configured in the inspector.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>The ids of the achievement and its requirements are created automatically. They identify saved progress, so don't change them once the game is released.</item>
/// <item>Duplicating the resource also copies its ids. Clear them on the copy, so that new ones are created.</item>
/// </list>
/// </remarks>
[Tool]
[GlobalClass]
public partial class AchievementDefinitionResource : Resource, IAchievementDefinition
{
    #region Variables

    [Export]
    private string _id { get; set; }

    /// <summary>
    /// The image for the game's UI.
    /// </summary>
    [Export]
    public Texture2D Icon { get; set; }

    [Export]
    private AchievementDefinitionResource[] _prerequisiteAchievements { get; set; }

    [Export]
    private AchievementPlatformIdResource[] _achievementPlatformExternalIds { get; set; }

    [Export]
    private AchievementRequirementResource[] _requirements { get; set; }

    [Export]
    private AchievementSessionPolicyResource AchievementSessionPolicy { get; set; }


    private AchievementSessionPolicy _sessionPolicy;
    private Guid _achievementId;

    #endregion

    #region IAchievementDefinition

    /// <inheritdoc/>
    [Export]
    public string Category { get; set; }

    /// <inheritdoc/>
    [Export]
    public string Name { get; set; }

    /// <summary>
    /// What players are told about the achievement.
    /// </summary>
    [Export]
    public string Description { get; set; }

    /// <inheritdoc/>
    [Export]
    public int Points { get; set; }


    /// <inheritdoc/>
    [Export]
    public AchievementVisibility Visibility { get; set; }

    /// <inheritdoc/>
    [Export]
    public AchievementMilestoneInterval MilestoneInterval { get; set; }

    /// <inheritdoc/>
    public AchievementSessionPolicy SessionPolicy
    {
        get
        {
            if (AchievementSessionPolicy is null)
            {
                return null;
            }
            if (_sessionPolicy is null)
            {
                _sessionPolicy = new AchievementSessionPolicy()
                {
                    CompletionBehavior = AchievementSessionPolicy.CompletionBehavior,
                    PersistenceMode = AchievementSessionPolicy.PersistenceMode
                };
            }

            return _sessionPolicy;
        }
    }

    /// <inheritdoc/>
    public ICollection<Guid> PrerequisiteAchievementIds => _prerequisiteAchievements?.Select(achievement => achievement.Id).ToArray() ?? [];

    /// <inheritdoc/>
    public Guid Id
    {
        get
        {
            if (_achievementId == Guid.Empty)
            {
                Initialize();
            }
            return _achievementId;
        }
    }

    /// <inheritdoc/>
    public ICollection<IAchievementRequirement> Requirements => _requirements ?? [];

    /// <inheritdoc/>
    public Dictionary<AchievementPlatformName, string> ExternalIds => _achievementPlatformExternalIds?.ToDictionary(platformId => GetPlatformName(platformId.PlatformName), platformId => platformId.Id) ?? [];

    #endregion

    #region Constructors

    /// <summary>
    /// Creates an achievement, with a new id if it doesn't have one.
    /// </summary>
    public AchievementDefinitionResource()
    {
        CallDeferred(nameof(Initialize));
    }

    #endregion

    #region Helpers

    private AchievementPlatformName GetPlatformName(AchievementPlatformOption name)
        => name switch
        {
            AchievementPlatformOption.AppleGameCenter => AchievementPlatformName.AppleGameCenter,
            AchievementPlatformOption.GooglePlay => AchievementPlatformName.GooglePlay,
            AchievementPlatformOption.Steam => AchievementPlatformName.Steam,
            _ => AchievementPlatformName.Unknown
        };

    private void Initialize()
    {
        if (string.IsNullOrWhiteSpace(_id))
        {
            _id = Guid.NewGuid().ToString();
            GD.Print($"Initializing new Godot Achievement Resource with Id: {_id}");
        }

        _achievementId = Guid.Parse(_id);
    }

    #endregion
}
