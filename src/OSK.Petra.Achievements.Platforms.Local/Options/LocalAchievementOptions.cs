using System;
using System.Collections.Generic;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Platforms.Local.Options;

/// <summary>
/// Options for saving achievement progress to files.
/// </summary>
public class LocalAchievementOptions
{
    #region Variables

    /// <summary>
    /// The folder with a file for each player.
    /// </summary>
    public string DirectoryPath { get; internal set; } = string.Empty;

    internal Dictionary<string, Type> ProgressTypes { get; } = new()
    {
        ["incremental"] = typeof(IncrementalProgress)
    };

    #endregion

    #region Api

    /// <summary>
    /// Allows a custom type of progress to be saved.
    /// </summary>
    /// <remarks>
    /// 💡Notes:
    /// <list type="bullet">
    /// <item>The type is written with System.Text.Json, so its values must be public properties that can be set by it.</item>
    /// <item>If the class is renamed after the game is released, use its old name here so that existing saves can still be loaded.</item>
    /// </list>
    /// </remarks>
    /// <typeparam name="TProgress">The type of progress.</typeparam>
    /// <param name="name">A unique name for the type in the save file, or null to use the name of the class.</param>
    /// <returns>The same options, for chaining.</returns>
    public LocalAchievementOptions AddProgressType<TProgress>(string? name = null)
        where TProgress : IAchievementProgress
    {
        ProgressTypes.Add(name ?? typeof(TProgress).Name, typeof(TProgress));
        return this;
    }

    #endregion
}
