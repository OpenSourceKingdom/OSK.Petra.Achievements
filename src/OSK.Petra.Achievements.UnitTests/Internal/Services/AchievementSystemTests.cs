using Microsoft.Extensions.Logging;
using Moq;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Achievements.UnitTests._Helpers;

namespace OSK.Petra.Achievements.UnitTests.Internal.Services;

public class AchievementSystemTests
{
    #region Variables

    private const string PlayerId = "player-1";

    private readonly List<IAchievementDefinition> _achievements = [];
    private readonly Mock<IAchievementDefinitionProvider> _mockProvider;
    private readonly Mock<IAchievementProgressRepository> _mockRepository;
    private readonly Mock<IAchievementPlatform> _mockPlatform;
    private readonly Mock<IAchievementPlatformProvider> _mockPlatformProvider;
    private readonly Mock<ILogger<AchievementSystem>> _mockLogger;
    private readonly AchievementSystem _system;

    #endregion

    #region Constructors

    public AchievementSystemTests()
    {
        _mockProvider = new Mock<IAchievementDefinitionProvider>();
        _mockRepository = new Mock<IAchievementProgressRepository>();
        _mockPlatform = new Mock<IAchievementPlatform>();
        _mockPlatformProvider = new Mock<IAchievementPlatformProvider>();
        _mockLogger = new Mock<ILogger<AchievementSystem>>();
        _mockLogger.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        _mockProvider.Setup(provider => provider.GetDefinitionsAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((long skip, long take, CancellationToken _) => Out.Page(_achievements.Skip((int)skip).Take((int)take), skip, take, _achievements.Count));
        _mockRepository.Setup(repository => repository.SaveProgressAsync(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<AchievementProgressionState>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.Success());
        _mockPlatform.Setup(platform => platform.Name).Returns(AchievementPlatformName.Steam);
        _mockPlatform.Setup(platform => platform.InitializeAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Out.Success());
        _mockPlatform.Setup(platform => platform.UpdateAchievementProgressAsync(It.IsAny<IReadOnlyCollection<AchievementStatePair>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.Success());
        SetupSavedStates();
        SetupPlatformStates();

        _system = new AchievementSystem(_mockProvider.Object, _mockRepository.Object, _mockPlatformProvider.Object, Mock.Of<IServiceProvider>(), _mockLogger.Object);
    }

    #endregion

    #region StartSessionAsync

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task StartSessionAsync_BlankPlayerId_ThrowsArgumentException(string? playerId)
    {
        // Arrange/Act/Assert
        await Assert.ThrowsAsync<ArgumentException>(() => StartAsync(playerId!));
    }

    [Fact]
    public async Task StartSessionAsync_NewPlayer_StartsWithInitialProgress()
    {
        // Arrange
        var open = AddAchievement(new TestAchievement(new TestRequirement(1000, initialValue: 600)));
        var locked = AddAchievement(new TestAchievement(new TestRequirement(1)) { PrerequisiteAchievementIds = [open.Id] });

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(PlayerId, output.Data.PlayerId);
        Assert.True(GetState(output, open).Unlocked);
        Assert.Equal(600, GetValue(GetState(output, open)));
        Assert.False(GetState(output, locked).Unlocked);
    }

    [Fact]
    public async Task StartSessionAsync_MoreAchievementsThanOnePage_LoadsAllOfThem()
    {
        // Arrange
        for (var i = 0; i < 250; i++)
        {
            AddAchievement(new TestAchievement(new TestRequirement(1)));
        }

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(250, output.Data.GetAchievements().Count);
    }

    [Fact]
    public async Task StartSessionAsync_PlayerAlreadyActive_ReturnsDuplicateData()
    {
        // Arrange
        await StartAsync();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(OutputStatus.DuplicateData, output.StatusCode.Status);
    }

    [Fact]
    public async Task StartSessionAsync_OtherPlayerActive_StartsSession()
    {
        // Arrange
        await StartAsync();

        // Act
        var output = await StartAsync("player-2");

        // Assert
        Assert.True(output.IsSuccessful);
    }

    [Fact]
    public async Task StartSessionAsync_PreviousSessionEnded_StartsSession()
    {
        // Arrange
        var previous = await StartAsync();
        await previous.Data.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Act
        var output = await StartAsync();

        // Assert
        Assert.True(output.IsSuccessful);
    }

    [Fact]
    public async Task StartSessionAsync_ProviderFails_ReturnsProviderError()
    {
        // Arrange
        _mockProvider.Setup(provider => provider.GetDefinitionsAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.InvalidRequest("Bad configuration.").AsPage<IAchievementDefinition>());

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
    }

    [Fact]
    public async Task StartSessionAsync_LoadFails_ReturnsRepositoryError()
    {
        // Arrange
        SetupLoadFailure();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
    }

    [Fact]
    public async Task StartSessionAsync_PreviousStartFailed_StartsSession()
    {
        // Arrange
        SetupLoadFailure();
        await StartAsync();
        SetupSavedStates();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.True(output.IsSuccessful);
    }

    [Fact]
    public async Task StartSessionAsync_TargetRaisedSinceSave_KeepsProgressTowardsNewTarget()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(10)));
        SetupSavedStates(CreateState(achievement, value: 4, target: 5));

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(0.4f, GetState(output, achievement).GetProgress());
    }

    [Fact]
    public async Task StartSessionAsync_TargetRaisedAfterCompletion_StaysCompleted()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(10)));
        SetupSavedStates(CreateState(achievement, value: 5, target: 5, completed: true));

        // Act
        var output = await StartAsync();

        // Assert
        Assert.NotNull(GetState(output, achievement).CompletedTime);
        Assert.Equal(1, GetState(output, achievement).GetProgress());
    }

    [Fact]
    public async Task StartSessionAsync_AchievementAddedAfterPrerequisiteCompleted_StartsUnlocked()
    {
        // Arrange
        var prerequisite = AddAchievement(new TestAchievement(new TestRequirement(1)));
        var added = AddAchievement(new TestAchievement(new TestRequirement(5)) { PrerequisiteAchievementIds = [prerequisite.Id] });
        SetupSavedStates(CreateState(prerequisite, value: 1, target: 1, completed: true));

        // Act
        var output = await StartAsync();

        // Assert
        Assert.True(GetState(output, added).Unlocked);
        Assert.Equal(0, GetValue(GetState(output, added)));
    }

    [Fact]
    public async Task StartSessionAsync_CompletedOnlyOnPlatform_CompletesAndSavesLocally()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        SetupSavedStates(CreateState(achievement, value: 2, target: 5, pending: true));
        SetupPlatformStates(CreateState(achievement, value: 5, target: 5, completed: true));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.NotNull(GetState(output, achievement).CompletedTime);
        _mockRepository.Verify(repository => repository.SaveProgressAsync(PlayerId,
            It.Is<IReadOnlyCollection<AchievementProgressionState>>(states => states.Single().CompletedTime != null && !states.Single().IsSyncPending), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task StartSessionAsync_NewDevice_UsesPlatformProgress()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        SetupPlatformStates(CreateState(achievement, value: 3, target: 5));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(3, GetValue(GetState(output, achievement)));
    }

    [Fact]
    public async Task StartSessionAsync_LocalProgressDiffersFromPlatform_KeepsLocalProgress()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        SetupSavedStates(CreateState(achievement, value: 4, target: 5));
        SetupPlatformStates(CreateState(achievement, value: 3, target: 5));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(4, GetValue(GetState(output, achievement)));
    }

    [Fact]
    public async Task StartSessionAsync_PlatformProgressCannotBeSaved_ReturnsRepositoryError()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        SetupPlatformStates(CreateState(achievement, value: 3, target: 5));
        _mockRepository.Setup(repository => repository.SaveProgressAsync(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<AchievementProgressionState>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.InvalidRequest("The disk is full."));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
    }

    [Fact]
    public async Task StartSessionAsync_CompletionPendingFromEarlierSession_UpdatesPlatform()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)));
        SetupSavedStates(CreateState(achievement, value: 1, target: 1, completed: true, pending: true));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        _mockPlatform.Verify(platform => platform.UpdateAchievementProgressAsync(
            It.Is<IReadOnlyCollection<AchievementStatePair>>(pairs => pairs.Single().Achievement == achievement && pairs.Single().ProgressionState.CompletedTime != null), It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(GetState(output, achievement).IsSyncPending);
    }

    [Fact]
    public async Task StartSessionAsync_PlatformInitializationFails_StartsLocalSession()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)));
        SetupSavedStates(CreateState(achievement, value: 1, target: 1, completed: true, pending: true));
        _mockPlatform.Setup(platform => platform.InitializeAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Out.InvalidRequest("Not signed in."));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.True(GetState(output, achievement).IsSyncPending);
        _mockPlatform.Verify(platform => platform.UpdateAchievementProgressAsync(It.IsAny<IReadOnlyCollection<AchievementStatePair>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task StartSessionAsync_PlatformProgressUnavailable_StartsLocalSession()
    {
        // Arrange
        _mockPlatform.Setup(platform => platform.GetProgressAsync(It.IsAny<IReadOnlyCollection<IAchievementDefinition>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.InvalidRequest<IReadOnlyCollection<AchievementProgressionState>>("Offline."));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.True(output.IsSuccessful);
    }

    [Fact]
    public async Task StartSessionAsync_PlayerWithoutPlatform_DoesNotUsePlatform()
    {
        // Arrange
        SetupPlatform();

        // Act
        var output = await StartAsync("player-2");

        // Assert
        Assert.True(output.IsSuccessful);
        _mockPlatform.Verify(platform => platform.InitializeAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task StartSessionAsync_AchievementWithoutPlatformId_IsNotTrackedOnlineOrOffline(bool isOnline)
    {
        // Arrange
        var available = AddAchievement(new TestAchievement(new TestRequirement(1)));
        AddAchievement(new TestAchievement(new TestRequirement(1)) { ExternalIds = [] });
        AddAchievement(new TestAchievement(new TestRequirement(1)) { ExternalIds = new() { [AchievementPlatformName.Steam] = "" } });
        AddAchievement(new TestAchievement(new TestRequirement(1)) { ExternalIds = new() { [AchievementPlatformName.GooglePlay] = "google-id" } });
        _mockPlatform.Setup(platform => platform.InitializeAsync(It.IsAny<CancellationToken>())).ReturnsAsync(isOnline ? Out.Success() : Out.InvalidRequest("Offline."));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Same(available, Assert.Single(output.Data.GetAchievements()).Achievement);
    }

    [Fact]
    public async Task StartSessionAsync_NoPlatform_TracksAchievementsWithoutPlatformId()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)) { ExternalIds = [] });

        // Act
        var output = await StartAsync();

        // Assert
        Assert.Same(achievement, Assert.Single(output.Data.GetAchievements()).Achievement);
    }

    [Fact]
    public async Task StartSessionAsync_PrerequisiteWithoutPlatformId_LogsWarning()
    {
        // Arrange
        var prerequisite = AddAchievement(new TestAchievement(new TestRequirement(1)) { ExternalIds = [] });
        AddAchievement(new TestAchievement(new TestRequirement(1)) { PrerequisiteAchievementIds = [prerequisite.Id] });
        SetupPlatform();

        // Act
        await StartAsync();

        // Assert
        VerifyWarnings(Times.Once());
    }

    [Fact]
    public async Task StartSessionAsync_PrerequisiteWithPlatformId_DoesNotLogWarning()
    {
        // Arrange
        var prerequisite = AddAchievement(new TestAchievement(new TestRequirement(1)));
        AddAchievement(new TestAchievement(new TestRequirement(1)) { PrerequisiteAchievementIds = [prerequisite.Id] });
        SetupPlatform();

        // Act
        await StartAsync();

        // Assert
        VerifyWarnings(Times.Never());
    }

    [Fact]
    public async Task StartSessionAsync_UnavailablePrerequisiteAlreadyCompleted_UnlocksWithoutWarning()
    {
        // Arrange
        var prerequisite = AddAchievement(new TestAchievement(new TestRequirement(1)) { ExternalIds = [] });
        var dependent = AddAchievement(new TestAchievement(new TestRequirement(1)) { PrerequisiteAchievementIds = [prerequisite.Id] });
        SetupSavedStates(CreateState(prerequisite, value: 1, target: 1, completed: true));
        SetupPlatform();

        // Act
        var output = await StartAsync();

        // Assert
        Assert.True(GetState(output, dependent).Unlocked);
        VerifyWarnings(Times.Never());
    }

    #endregion

    #region ProcessEventAsync

    [Fact]
    public async Task ProcessEventAsync_NullEvent_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await _system.ProcessEventAsync(null!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ProcessEventAsync_NoActiveSessions_IgnoresEvent()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(1)));

        // Act
        var output = await _system.ProcessEventAsync(new TestProgressEvent(), TestContext.Current.CancellationToken);

        // Assert
        Assert.True(output.IsSuccessful);
        VerifySaves(PlayerId, Times.Never());
    }

    [Fact]
    public async Task ProcessEventAsync_TwoActiveSessions_UpdatesBothPlayers()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        var first = await StartAsync();
        var second = await StartAsync("player-2");

        // Act
        await _system.ProcessEventAsync(new TestProgressEvent(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, GetValue(GetState(first, achievement)));
        Assert.Equal(1, GetValue(GetState(second, achievement)));
    }

    [Fact]
    public async Task ProcessEventAsync_OneSessionFails_ReturnsErrorAndUpdatesTheOther()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        await StartAsync();
        var second = await StartAsync("player-2");
        _mockRepository.Setup(repository => repository.SaveProgressAsync(PlayerId, It.IsAny<IReadOnlyCollection<AchievementProgressionState>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.InvalidRequest("The disk is full."));

        // Act
        var output = await _system.ProcessEventAsync(new TestProgressEvent(), TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
        Assert.Equal(1, GetValue(GetState(second, achievement)));
    }

    #endregion

    #region Helpers

    private TestAchievement AddAchievement(TestAchievement achievement)
    {
        _achievements.Add(achievement);
        return achievement;
    }

    private Task<Output<IAchievementSession>> StartAsync(string playerId = PlayerId)
        => _system.StartSessionAsync(playerId, TestContext.Current.CancellationToken);

    private void VerifyWarnings(Times times)
        => _mockLogger.Verify(logger => logger.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);

    private void SetupPlatform()
        => _mockPlatformProvider.Setup(provider => provider.GetPlatform(PlayerId)).Returns(_mockPlatform.Object);

    private void SetupSavedStates(params AchievementProgressionState[] states)
        => _mockRepository.Setup(repository => repository.GetProgressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.Success<IReadOnlyCollection<AchievementProgressionState>>(states));

    private void SetupLoadFailure()
        => _mockRepository.Setup(repository => repository.GetProgressAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.InvalidRequest<IReadOnlyCollection<AchievementProgressionState>>("The file is corrupt."));

    private void SetupPlatformStates(params AchievementProgressionState[] states)
        => _mockPlatform.Setup(platform => platform.GetProgressAsync(It.IsAny<IReadOnlyCollection<IAchievementDefinition>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Out.Success<IReadOnlyCollection<AchievementProgressionState>>(states));

    private void VerifySaves(string playerId, Times times)
        => _mockRepository.Verify(repository => repository.SaveProgressAsync(playerId, It.IsAny<IReadOnlyCollection<AchievementProgressionState>>(), It.IsAny<CancellationToken>()), times);

    private static AchievementProgressionState CreateState(TestAchievement achievement, int value, int target, bool completed = false, bool pending = false)
    {
        var requirementId = achievement.Requirements.Single().Id;
        return new AchievementProgressionState
        {
            AchievementId = achievement.Id,
            Unlocked = true,
            CompletedTime = completed ? DateTimeOffset.UnixEpoch : null,
            IsSyncPending = pending,
            Progressions = new Dictionary<Guid, IAchievementProgress>
            {
                [requirementId] = new IncrementalProgress { RequirementId = requirementId, CurrentValue = value, TargetValue = target }
            }
        };
    }

    private static AchievementProgressionState GetState(Output<IAchievementSession> output, TestAchievement achievement)
        => output.Data.GetAchievements().Single(pair => pair.Achievement == achievement).ProgressionState;

    private static int GetValue(AchievementProgressionState state)
        => ((IncrementalProgress)state.Progressions.Values.Single()).CurrentValue;

    #endregion
}
