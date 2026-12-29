using System;
using System.Collections.Generic;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.Platforms.Local.Options;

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
    /// <item>Keep the name the same once the game is released, because it's how saved progress is matched to the type.</item>
    /// </list>
    /// </remarks>
    /// <typeparam name="TProgress">The type of progress.</typeparam>
    /// <param name="name">A unique name for the type in the save file.</param>
    /// <returns>The same options, for chaining.</returns>
    public LocalAchievementOptions AddProgressType<TProgress>(string name)
        where TProgress : IAchievementProgress
    {
        ProgressTypes.Add(name, typeof(TProgress));
        return this;
    }

    #endregion
}
