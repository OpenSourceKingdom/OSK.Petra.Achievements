using System;
using System.Diagnostics.CodeAnalysis;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Models;

/// <summary>
/// The base for describing a platform, so that it's only created if the game is running on it.
/// </summary>
/// <typeparam name="TPlatform">The platform. Its constructor can use any registered service.</typeparam>
public abstract class AchievementPlatformDescriptor<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TPlatform> : IAchievementPlatformDescriptor
    where TPlatform : class, IAchievementPlatform
{
    #region IAchievementPlatformDescriptor

    /// <inheritdoc/>
    public abstract AchievementPlatformName PlatformName { get; }

    /// <inheritdoc/>
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    public Type AchievementPlatformType => typeof(TPlatform);

    #endregion
}
