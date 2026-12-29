using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Godot.Achievements.Data.Achievements;

[Tool]
[GlobalClass]
public partial class GodotAchievement : Resource, IAchievement
{
    #region Variables

    [Export]
    private string _id { get; set; }

    [Export]
    public Texture2D Icon { get; set; }

    [Export]
    private GodotAchievement[] _prerequisiteAchievements { get; set; }

    [Export]
    private GodotAchievementPlatformId[] _ahievementPlatformExternalIds { get; set; }

    [Export]
    private GodotAchievementRequirement[] _requirements { get; set; }

    [Export]
    private GodotAchievementSessionPolicy AchievementSessionPolicy { get; set; }


    private AchievementSessionPolicy _sessionPolicy;
    private Guid _achievementId;

    #endregion

    #region IAchievement

    [Export]
    public string Category { get; set; }

    [Export]
    public string Name { get; set; }

    [Export]
    public string Description { get; set; }

    [Export]
    public int Points { get; set; }


    [Export]
    public AchievementVisibility Visibility { get; set; }

    [Export]
    public AchievementMilestoneInterval MilestoneInterval { get; set; }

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

    public ICollection<Guid> PrerequisiteAchievementIds => _prerequisiteAchievements?.Select(achievement => achievement.Id).ToArray() ?? [];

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

    public ICollection<IAchievementRequirement> Requirements => _requirements ?? [];

    public Dictionary<AchievementPlatformName, string> ExternalIds => _ahievementPlatformExternalIds?.ToDictionary(platformId => GetPlatformName(platformId.PlatformName), platformId => platformId.Id) ?? [];

    #endregion

    #region Constructors

    public GodotAchievement()
    {
        CallDeferred(nameof(Initialize));
    }

    #endregion

    #region Helpers

    private AchievementPlatformName GetPlatformName(GodotAchievementPlatformName name)
        => name switch
        {
            GodotAchievementPlatformName.AppleGameCenter => AchievementPlatformName.AppleGameCenter,
            GodotAchievementPlatformName.GooglePlay => AchievementPlatformName.GooglePlay,
            GodotAchievementPlatformName.Steam => AchievementPlatformName.Steam,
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
