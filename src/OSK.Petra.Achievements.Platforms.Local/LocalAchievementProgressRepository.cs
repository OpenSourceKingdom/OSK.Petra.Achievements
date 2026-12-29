using Godot;
using Microsoft.Extensions.Options;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Storage.Local.Ports;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TowerDefenseLabs.Application.Shared.Adapters;
using TowerDefenseLabs.Application.Shared.Documents;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Platforms.Local.Options;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Platforms.Local;

public class LocalAchievementProgressRepository(ILocalStorageService storageService, IOptions<LocalAchievementPlatformOptions> options)
    : GodotLocalStorageRepository(storageService), IAchievementProgresssRepository
{
    #region Variables

    private const string AchievementFileName = "achievements.dat";

    #endregion

    #region IAchievementProgressRepository

    public async Task<Output<AchievementProgressionState>> GetProgressAsync(Guid achievementId, CancellationToken cancellationToken = default)
    {
        var getDataDocumentOutput = await GetDocumentAsync<AchievementDataDocument>(GetAchievementsFilePath(), cancellationToken);
        if (!getDataDocumentOutput.IsSuccessful)
        {
            return getDataDocumentOutput.As<AchievementProgressionState>();
        }

        var stateDocument = getDataDocumentOutput.Data.AchievementStateSubdocuments.FirstOrDefault(progression => progression.AchievementId == achievementId);
        return stateDocument is null
            ? Out.DataNotFound<AchievementProgressionState>($"No local state saved for achievement {stateDocument.AchievementId}")
            : Out.Success(GetState(stateDocument));
    }

    public async Task<Output<AchievementProgressionState>> SaveProgressAsync(AchievementProgressionState progressionState, CancellationToken cancellationToken = default)
    {
        var getDataDocumentOutput = await GetDocumentAsync<AchievementDataDocument>(GetAchievementsFilePath(), cancellationToken);
        if (!getDataDocumentOutput.IsSuccessful)
        {
            if (getDataDocumentOutput.StatusCode.Status != OutputStatus.DataNotFound)
            {
                return getDataDocumentOutput.As<AchievementProgressionState>();
            }
        }

        var achievementDataDocument = getDataDocumentOutput.Data ?? new AchievementDataDocument()
        {
            AchievementStateSubdocuments = []
        };

        var achievementIndex = achievementDataDocument.AchievementStateSubdocuments.FindIndex(state => state.AchievementId == progressionState.AchievementId);
        if (achievementIndex < 0)
        {
            achievementDataDocument.AchievementStateSubdocuments.Add(GetStateDocument(progressionState));
        }
        else
        {
            achievementDataDocument.AchievementStateSubdocuments[achievementIndex] = GetStateDocument(progressionState);
        }

        var saveOutput = await SaveDocumentAsync(achievementDataDocument, GetAchievementsFilePath(), allowOverwrite: true, cancellationToken);
        return saveOutput.IsSuccessful
            ? Out.Success(progressionState)
            : saveOutput.As<AchievementProgressionState>();
    }

    #endregion

    #region Helpers

    private AchievementProgressionState GetState(AchievementProgressionStateDocument document)
        => new()
        {
            AchievementId = document.AchievementId,
            Unlocked = document.Unlocked,
            CompletedTime = document.CompletedTime,
            Progressions = document.ProgressionSubdocuments.ToDictionary(
                progression => progression.RequirementId, 
                progression => (IAchievementProgress) new IncrementalProgress() { CurrentValue = progression.CurrentValue, RequirementId = progression.RequirementId })
        };

    private AchievementProgressionStateDocument GetStateDocument(AchievementProgressionState state)
        => new()
        {
            AchievementId = state.AchievementId,
            Unlocked = state.Unlocked,
            CompletedTime = state.CompletedTime,
            ProgressionSubdocuments = [.. state.Progressions.Values.OfType<IncrementalProgress>()
                                                                   .Select(progress => new IncrementalProgressSubdocument() { RequirementId = progress.RequirementId, CurrentValue = progress.CurrentValue })]
        };

    private string GetAchievementsFilePath()
        => ProjectSettings.GlobalizePath("user://".PathJoin(options.Value.AchievementDirectoryName).PathJoin(AchievementFileName));

    #endregion 
}
