using System;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// The name of a platform that has achievements.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Any name can be used, so platforms that aren't listed here are supported as well.</item>
/// <item>Names are case-sensitive.</item>
/// </list>
/// </remarks>
public readonly struct AchievementPlatformName : IEquatable<AchievementPlatformName>
{
    #region Static

    /// <summary>
    /// The name that's used when none is given.
    /// </summary>
    public static readonly AchievementPlatformName Unknown = "Unknown";

    /// <summary>
    /// The player's own device.
    /// </summary>
    public static readonly AchievementPlatformName Local = "Local";

    /// <summary>
    /// Steam.
    /// </summary>
    public static readonly AchievementPlatformName Steam = "Steam";

    /// <summary>
    /// Google Play Games.
    /// </summary>
    public static readonly AchievementPlatformName GooglePlay = "GooglePlay";

    /// <summary>
    /// Apple Game Center.
    /// </summary>
    public static readonly AchievementPlatformName AppleGameCenter = "AppleGameCenter";

    #endregion

    #region Variables

    /// <summary>
    /// The name of the platform.
    /// </summary>
    public string Name { get; }

    #endregion

    #region Constructors

    /// <summary>
    /// Creates a name.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>## <param name="name">The name of the platform. A blank name becomes <see cref="Unknown"/>.</param></item>
    /// </list>
    /// </remarks>
    public AchievementPlatformName(string name)
    {
        Name = string.IsNullOrWhiteSpace(name)
           ? Unknown.Name
           : name;
    }

    #endregion

    #region Object Overrides

    /// <inheritdoc/>
    public override string ToString() => Name;

    #endregion

    #region IEquatable

    /// <inheritdoc/>
    public bool Equals(AchievementPlatformName other)
        => string.Equals(Name, other.Name, StringComparison.Ordinal);

    /// <inheritdoc/>
    public override bool Equals(object obj)
        => obj is AchievementPlatformName other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
        => StringComparer.Ordinal.GetHashCode(Name);

    #endregion

    #region Operators

    /// <summary>
    /// Whether both names are the same.
    /// </summary>
    public static bool operator ==(AchievementPlatformName left, AchievementPlatformName right) => left.Equals(right);

    /// <summary>
    /// Whether the names are different.
    /// </summary>
    public static bool operator !=(AchievementPlatformName left, AchievementPlatformName right) => !left.Equals(right);

    /// <summary>
    /// Creates a name from text.
    /// </summary>
    public static implicit operator AchievementPlatformName(string value)
        => new(value);

    /// <summary>
    /// Gets the name as text.
    /// </summary>
    public static implicit operator string(AchievementPlatformName value)
        => value.Name;

    #endregion
}
