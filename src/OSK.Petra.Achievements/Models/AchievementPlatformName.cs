using System;

namespace OSK.Petra.Achievements.Models;

public readonly struct AchievementPlatformName : IEquatable<AchievementPlatformName>
{
    #region Static

    public static readonly AchievementPlatformName Unknown = "Unknown";
    public static readonly AchievementPlatformName Local = "Local";
    public static readonly AchievementPlatformName Steam = "Steam";
    public static readonly AchievementPlatformName GooglePlay = "GooglePlay";
    public static readonly AchievementPlatformName AppleGameCenter = "AppleGameCenter";

    #endregion

    #region Variables

    public string Name { get; }

    #endregion

    #region Constructors

    public AchievementPlatformName(string name)
    {
        Name = string.IsNullOrWhiteSpace(name)
           ? Unknown.Name
           : name;
    }

    #endregion

    #region Object Overrides

    public override string ToString() => Name;

    #endregion

    #region IEquatable

    public bool Equals(AchievementPlatformName other)
        => string.Equals(Name, other.Name, StringComparison.Ordinal);

    public override bool Equals(object obj)
        => obj is AchievementPlatformName other && Equals(other);

    public override int GetHashCode()
        => StringComparer.Ordinal.GetHashCode(Name);

    #endregion

    #region Operators

    public static bool operator ==(AchievementPlatformName left, AchievementPlatformName right) => left.Equals(right);
    public static bool operator !=(AchievementPlatformName left, AchievementPlatformName right) => !left.Equals(right);

    public static implicit operator AchievementPlatformName(string value)
        => new(value);

    public static implicit operator string(AchievementPlatformName value)
        => value.Name;

    #endregion
}
