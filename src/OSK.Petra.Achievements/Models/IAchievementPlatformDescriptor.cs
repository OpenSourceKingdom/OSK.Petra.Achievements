using OSK.Hexagonal.MetaData;
using System;
using System.Diagnostics.CodeAnalysis;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// Describes a platform, so that it's only created if the game is running on it.
/// </summary>
/// <remarks>
/// 💡Notes:
/// <list type="bullet">
/// <item>Extend <see cref="AchievementPlatformDescriptor{TPlatform}"/> instead of implementing this directly, because it makes sure that the type is a platform.</item>
/// <item>Descriptors are created on every device, so they shouldn't use the platform's SDK.</item>
/// </list>
/// </remarks>
public interface IAchievementPlatformDescriptor
{
    /// <summary>
    /// The name that chooses this platform, which must be the same as its <see cref="IAchievementPlatform.Name"/>.
    /// </summary>
    AchievementPlatformName PlatformName { get; }

    /// <summary>
    /// The type that implements <see cref="IAchievementPlatform"/>. Its constructor can use any registered service.
    /// </summary>
    // Trimmed builds, such as for iOS, would otherwise remove constructors that are only used through reflection
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type AchievementPlatformType { get; }
}
