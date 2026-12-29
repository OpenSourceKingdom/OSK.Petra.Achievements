using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Platforms.Local.Internal.Services;
using OSK.Petra.Achievements.Platforms.Local.Options;
using OSK.Petra.Achievements.Platforms.Local.UnitTests._Helpers;
using OSK.Serialization.Json.SystemTextJson;
using OSK.Storage.Local;
using OSK.Storage.Local.Ports;

namespace OSK.Petra.Achievements.Platforms.Local.UnitTests.Internal.Services;

public class LocalAchievementProgressRepositoryTests : IDisposable
{
    #region Variables

    private const string PlayerId = "player-1";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"petra-achievements-{Guid.NewGuid():N}");
    private readonly ServiceProvider _serviceProvider;
    private readonly LocalAchievementOptions _options;
    private readonly LocalAchievementProgressRepository _repository;

    #endregion

    #region Constructors

    public LocalAchievementProgressRepositoryTests()
    {
        _serviceProvider = new ServiceCollection().AddLocalStorage().AddSystemTextJsonSerialization().BuildServiceProvider();
        _options = new LocalAchievementOptions { DirectoryPath = _directory };
        _repository = CreateRepository();
    }

    #endregion

    #region GetProgressAsync

    [Fact]
    public async Task GetProgressAsync_NothingSaved_ReturnsEmpty()
    {
        // Arrange

        // Act
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Empty(output.Data);
    }

    [Fact]
    public async Task GetProgressAsync_SavedBeforeRestart_ReturnsSameState()
    {
        // Arrange
        var state = CreateState(3) with { CompletedTime = new DateTimeOffset(2026, 12, 29, 1, 2, 3, 456, TimeSpan.FromHours(-5)), IsSyncPending = true };
        await SaveAsync(state);

        // Act
        var output = await CreateRepository().GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        var result = Assert.Single(output.Data);
        Assert.Equal(state.AchievementId, result.AchievementId);
        Assert.True(result.Unlocked);
        Assert.Equal(state.CompletedTime, result.CompletedTime);
        Assert.True(result.IsSyncPending);
        Assert.Equal(state.Progressions, result.Progressions);
    }

    [Fact]
    public async Task GetProgressAsync_CustomProgressType_ReturnsItsValues()
    {
        // Arrange
        _options.AddProgressType<DistanceProgress>();
        await SaveAsync(CreateState(new DistanceProgress(Guid.NewGuid(), 12.5, ["cave", "forest"])));

        // Act
        var output = await CreateRepository().GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        var progress = Assert.IsType<DistanceProgress>(Assert.Single(output.Data).Progressions.Values.Single());
        Assert.Equal(12.5, progress.Meters);
        Assert.Equal(["cave", "forest"], progress.Places);
    }

    [Fact]
    public async Task GetProgressAsync_ProgressTypeRenamedSinceSave_ReturnsItsValues()
    {
        // Arrange
        _options.AddProgressType<DistanceProgress>();
        await SaveAsync(CreateState(new DistanceProgress(Guid.NewGuid(), 12.5, [])));
        _options.ProgressTypes.Remove("DistanceProgress");
        _options.AddProgressType<TravelProgress>("DistanceProgress");

        // Act
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        var progress = Assert.IsType<TravelProgress>(Assert.Single(output.Data).Progressions.Values.Single());
        Assert.Equal(12.5, progress.Meters);
    }

    [Fact]
    public async Task GetProgressAsync_ProgressTypeNoLongerRegistered_ReturnsError()
    {
        // Arrange
        _options.AddProgressType<DistanceProgress>("distance");
        await SaveAsync(CreateState(new DistanceProgress(Guid.NewGuid(), 1, [])));
        _options.ProgressTypes.Remove("distance");

        // Act
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
        Assert.Contains("distance", output.GetErrorString());
    }

    [Theory]
    [InlineData("Player-1")]
    [InlineData("../player-1")]
    [InlineData("CON")]
    [InlineData("a/b\\c:d*e?")]
    public async Task GetProgressAsync_SimilarOrUnsafePlayerId_KeepsPlayersApart(string otherPlayerId)
    {
        // Arrange
        await SaveAsync(CreateState(1));
        var otherState = CreateState(2);
        await _repository.SaveProgressAsync(otherPlayerId, [otherState], TestContext.Current.CancellationToken);

        // Act
        var output = await _repository.GetProgressAsync(otherPlayerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(otherState.AchievementId, Assert.Single(output.Data).AchievementId);
        Assert.Equal(2, Directory.GetFiles(_directory).Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"Achievements\": {")]
    public async Task GetProgressAsync_DamagedFileWithBackup_ReturnsBackup(string content)
    {
        // Arrange
        var state = CreateState(1);
        await SaveAsync(state);
        await SaveAsync(CreateState(2));
        await WriteSaveFileAsync(content);

        // Act
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(state.AchievementId, Assert.Single(output.Data).AchievementId);
    }

    [Fact]
    public async Task GetProgressAsync_DamagedFileWithoutBackup_ReturnsError()
    {
        // Arrange
        await SaveAsync(CreateState(1));
        await WriteSaveFileAsync("{");

        // Act
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
    }

    [Fact]
    public async Task GetProgressAsync_FileInUse_ReturnsErrorInsteadOfOlderBackup()
    {
        // Arrange
        await SaveAsync(CreateState(1));
        await SaveAsync(CreateState(2));
        using var openFile = File.Open(GetSaveFile(), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        // Act
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
    }

    #endregion

    #region SaveProgressAsync

    [Fact]
    public async Task SaveProgressAsync_AchievementSavedBefore_ReplacesOnlyThatState()
    {
        // Arrange
        var original = CreateState(1);
        var other = CreateState(5);
        await SaveAsync(original, other);
        var requirementId = original.Progressions.Keys.Single();
        var updated = original with { Progressions = new Dictionary<Guid, IAchievementProgress> { [requirementId] = CreateProgress(requirementId, 2) } };

        // Act
        await _repository.SaveProgressAsync(PlayerId, [updated], TestContext.Current.CancellationToken);

        // Assert
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);
        Assert.Equal(2, output.Data.Count);
        Assert.Equal(2, GetValue(output.Data.Single(state => state.AchievementId == original.AchievementId)));
        Assert.Equal(5, GetValue(output.Data.Single(state => state.AchievementId == other.AchievementId)));
    }

    [Fact]
    public async Task SaveProgressAsync_SeveralAtOnce_KeepsAllOfThem()
    {
        // Arrange
        var states = Enumerable.Range(0, 20).Select(CreateState).ToArray();

        // Act
        await Task.WhenAll(states.Select(state => _repository.SaveProgressAsync(PlayerId, [state], TestContext.Current.CancellationToken)));

        // Assert
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);
        Assert.Equal(20, output.Data.Count);
    }

    [Fact]
    public async Task SaveProgressAsync_UnregisteredProgressType_ReturnsErrorWithoutSaving()
    {
        // Arrange
        var state = CreateState(new DistanceProgress(Guid.NewGuid(), 1, []));

        // Act
        var output = await _repository.SaveProgressAsync(PlayerId, [state], TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
        Assert.Contains(nameof(DistanceProgress), output.GetErrorString());
        Assert.False(Directory.Exists(_directory));
    }

    [Fact]
    public async Task SaveProgressAsync_DamagedFileWithoutBackup_ReturnsErrorAndKeepsFile()
    {
        // Arrange
        await SaveAsync(CreateState(1));
        await WriteSaveFileAsync("{ damaged");

        // Act
        var output = await _repository.SaveProgressAsync(PlayerId, [CreateState(2)], TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
        Assert.Equal("{ damaged", await File.ReadAllTextAsync(GetSaveFile(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SaveProgressAsync_EarlierSaveInterrupted_SavesAndRemovesLeftoverFile()
    {
        // Arrange
        await SaveAsync(CreateState(1));
        await File.WriteAllTextAsync(Path.ChangeExtension(GetSaveFile(), ".new.json"), "{ \"Achiev", TestContext.Current.CancellationToken);

        // Act
        await _repository.SaveProgressAsync(PlayerId, [CreateState(2)], TestContext.Current.CancellationToken);

        // Assert
        var output = await _repository.GetProgressAsync(PlayerId, TestContext.Current.CancellationToken);
        Assert.Equal(2, output.Data.Count);
        Assert.Empty(Directory.GetFiles(_directory, "*.new.json"));
    }

    [Fact]
    public async Task SaveProgressAsync_FileBrieflyHeldByOtherProgram_SavesOnceReleased()
    {
        // Arrange
        await SaveAsync(CreateState(1));
        await SaveAsync(CreateState(2));
        var heldFile = File.Open(Directory.GetFiles(_directory, "*.backup.json").Single(), FileMode.Open, FileAccess.Read, FileShare.Read);

        // Act
        var saveTask = _repository.SaveProgressAsync(PlayerId, [CreateState(3)], TestContext.Current.CancellationToken);
        await Task.Delay(30, TestContext.Current.CancellationToken);
        await heldFile.DisposeAsync();
        var output = await saveTask;

        // Assert
        Assert.True(output.IsSuccessful);
    }

    [Fact]
    public async Task SaveProgressAsync_DirectoryCannotBeCreated_ReturnsError()
    {
        // Arrange
        await File.WriteAllTextAsync(_directory, string.Empty, TestContext.Current.CancellationToken);

        // Act
        var output = await _repository.SaveProgressAsync(PlayerId, [CreateState(1)], TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
    }

    #endregion

    #region Helpers

    public void Dispose()
    {
        _serviceProvider.Dispose();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
        else
        {
            File.Delete(_directory);
        }
    }

    private LocalAchievementProgressRepository CreateRepository()
        => new(_serviceProvider.GetRequiredService<ILocalStorageService>(), Microsoft.Extensions.Options.Options.Create(_options),
            NullLogger<LocalAchievementProgressRepository>.Instance);

    private async Task SaveAsync(params AchievementProgressionState[] states)
    {
        var output = await _repository.SaveProgressAsync(PlayerId, states, TestContext.Current.CancellationToken);
        Assert.True(output.IsSuccessful);
    }

    // The new and backup files have a second extension
    private string GetSaveFile()
        => Directory.GetFiles(_directory).Single(file => Path.GetFileName(file).Count(character => character is '.') is 1);

    private Task WriteSaveFileAsync(string content)
        => File.WriteAllTextAsync(GetSaveFile(), content, TestContext.Current.CancellationToken);

    private static AchievementProgressionState CreateState(int value)
        => CreateState(CreateProgress(Guid.NewGuid(), value));

    private static AchievementProgressionState CreateState(IAchievementProgress progress)
        => new()
        {
            AchievementId = Guid.NewGuid(),
            Unlocked = true,
            Progressions = new Dictionary<Guid, IAchievementProgress> { [progress.RequirementId] = progress }
        };

    private static IncrementalProgress CreateProgress(Guid requirementId, int value)
        => new() { RequirementId = requirementId, CurrentValue = value, TargetValue = 10 };

    private static int GetValue(AchievementProgressionState state)
        => ((IncrementalProgress)state.Progressions.Values.Single()).CurrentValue;

    #endregion
}
