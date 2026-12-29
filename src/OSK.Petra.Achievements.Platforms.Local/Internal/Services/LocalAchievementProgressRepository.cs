using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Storage.Local.Models;
using OSK.Storage.Local.Options;
using OSK.Storage.Local.Ports;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Platforms.Local.Internal.Documents;
using OSK.Petra.Achievements.Platforms.Local.Options;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Platforms.Local.Internal.Services;

internal partial class LocalAchievementProgressRepository(ILocalStorageService storageService, IOptions<LocalAchievementOptions> options,
    ILogger<LocalAchievementProgressRepository> logger) : IAchievementProgressRepository
{
    #region Variables

    private const int MaxReplaceAttempts = 10;
    private static readonly TimeSpan ReplaceRetryDelay = TimeSpan.FromMilliseconds(20);

    private readonly SemaphoreSlim _fileLock = new(1, 1);

    #endregion

    #region IAchievementProgressRepository

    public async Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetProgressAsync(string playerId, CancellationToken cancellationToken = default)
    {
        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            var loadOutput = await LoadAsync(playerId, cancellationToken);
            if (!loadOutput.IsSuccessful)
            {
                return loadOutput.As<IReadOnlyCollection<AchievementProgressionState>>();
            }

            var unknownType = loadOutput.Data.Achievements.Values
                .SelectMany(achievement => achievement.Progressions.Values)
                .FirstOrDefault(progress => !options.Value.ProgressTypes.ContainsKey(progress.Type))?.Type;
            if (unknownType is not null)
            {
                return Out.InvalidRequest<IReadOnlyCollection<AchievementProgressionState>>(
                    $"The saved progress type '{unknownType}' is not registered. Add it with {nameof(LocalAchievementOptions.AddProgressType)}.");
            }

            return Out.Success<IReadOnlyCollection<AchievementProgressionState>>(
                [.. loadOutput.Data.Achievements.Select(achievement => CreateState(achievement.Key, achievement.Value))]);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Out.Fault<IReadOnlyCollection<AchievementProgressionState>>(ex);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    public async Task<Output> SaveProgressAsync(string playerId, IReadOnlyCollection<AchievementProgressionState> progressionStates, CancellationToken cancellationToken = default)
    {
        var unknownType = progressionStates
            .SelectMany(state => state.Progressions.Values)
            .FirstOrDefault(progress => !options.Value.ProgressTypes.ContainsValue(progress.GetType()))?.GetType();
        if (unknownType is not null)
        {
            return Out.InvalidRequest($"The progress type {unknownType.FullName} is not registered, so it can't be saved. Add it with {nameof(LocalAchievementOptions.AddProgressType)}.");
        }

        await _fileLock.WaitAsync(cancellationToken);
        try
        {
            var loadOutput = await LoadAsync(playerId, cancellationToken);
            if (!loadOutput.IsSuccessful)
            {
                return loadOutput;
            }

            foreach (var state in progressionStates)
            {
                loadOutput.Data.Achievements[state.AchievementId] = CreateDocument(state);
            }

            return await WriteAsync(playerId, loadOutput.Data, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Out.Fault(ex);
        }
        finally
        {
            _fileLock.Release();
        }
    }

    #endregion

    #region Helpers

    private async Task<Output<PlayerDocument>> LoadAsync(string playerId, CancellationToken cancellationToken)
    {
        string[] filePaths = [.. new[] { GetFilePath(playerId), GetFilePath(playerId, ".backup") }.Where(File.Exists)];
        if (filePaths.Length is 0)
        {
            return Out.Success(new PlayerDocument { PlayerId = playerId });
        }

        foreach (var filePath in filePaths)
        {
            var fileOutput = await storageService.GetAsync(filePath, cancellationToken);
            if (!fileOutput.IsSuccessful)
            {
                return fileOutput.As<PlayerDocument>();
            }

            try
            {
                using var file = fileOutput.Data;
                var document = await file.StreamAsAsync<PlayerDocument>(cancellationToken);

                return Out.Success(document ?? throw new InvalidDataException("The file has no data."));
            }
            // The backup is older, so it's only used if the file is damaged and not if it just couldn't be read this time
            catch (Exception ex) when (ex is not (IOException or OperationCanceledException))
            {
                LogDamagedFileWarning(logger, ex, filePath);
            }
        }

        return Out.InvalidRequest<PlayerDocument>($"The achievement progress in {filePaths[0]} is damaged and there is no backup that can be used.");
    }

    // The file is only replaced once the new one is complete, so that closing the game while it's being written doesn't lose anything
    private async Task<Output> WriteAsync(string playerId, PlayerDocument document, CancellationToken cancellationToken)
    {
        var filePath = GetFilePath(playerId);
        var newFilePath = GetFilePath(playerId, ".new");

        var saveOutput = await storageService.SaveAsync(document, newFilePath, new LocalSaveOptions { SavePermissions = SavePermissionType.AllowOverwrite }, cancellationToken);
        if (!saveOutput.IsSuccessful)
        {
            return saveOutput;
        }

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Replace(newFilePath, filePath, GetFilePath(playerId, ".backup"), ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(newFilePath, filePath);
                }

                return Out.Success();
            }
            // Windows doesn't replace a file while another program, such as a virus scanner, has it open. That's usually over in a moment
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < MaxReplaceAttempts)
            {
                await Task.Delay(ReplaceRetryDelay, cancellationToken);
            }
        }
    }

    // Player ids can have characters that aren't allowed in file names, or only differ by case, so they're hashed
    private string GetFilePath(string playerId, string suffix = "")
    {
        using var sha256 = SHA256.Create();
        var fileName = BitConverter.ToString(sha256.ComputeHash(Encoding.UTF8.GetBytes(playerId))).Replace("-", string.Empty);

        return Path.Combine(options.Value.DirectoryPath, $"{fileName}{suffix}.json");
    }

    private AchievementDocument CreateDocument(AchievementProgressionState state)
        => new()
        {
            Unlocked = state.Unlocked,
            CompletedTime = state.CompletedTime,
            IsSyncPending = state.IsSyncPending,
            Progressions = state.Progressions.ToDictionary(progress => progress.Key, progress => new ProgressDocument
            {
                Type = options.Value.ProgressTypes.First(type => type.Value == progress.Value.GetType()).Key,
                Data = JsonSerializer.SerializeToElement(progress.Value, progress.Value.GetType())
            })
        };

    private AchievementProgressionState CreateState(Guid achievementId, AchievementDocument document)
        => new()
        {
            AchievementId = achievementId,
            Unlocked = document.Unlocked,
            CompletedTime = document.CompletedTime,
            IsSyncPending = document.IsSyncPending,
            Progressions = document.Progressions.ToDictionary(progress => progress.Key,
                progress => (IAchievementProgress)progress.Value.Data.Deserialize(options.Value.ProgressTypes[progress.Value.Type])!)
        };

    #endregion

    #region Logging

    [LoggerMessage(eventId: 1, level: LogLevel.Warning, "The achievement progress in {filePath} is damaged, so the backup is used if there is one.")]
    private static partial void LogDamagedFileWarning(ILogger logger, Exception exception, string filePath);

    #endregion
}
