using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Internal;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Achievements.UnitTests._Helpers;

namespace OSK.Petra.Achievements.UnitTests.Internal.Services;

public class AchievementSessionTests
{
    #region Variables

    private const string PlayerId = "player-1";

    private readonly List<AchievementEntry> _entries = [];
    private readonly List<IAchievementSystemEvent> _events = [];
    private readonly Dictionary<Guid, AchievementProgressionState> _savedStates = [];
    private readonly Mock<IAchievementProgressRepository> _mockRepository;
    private readonly Mock<IAchievementPlatform> _mockPlatform;
    private readonly Mock<Action> _mockOnEnded;
    private readonly AchievementSession _session;

    #endregion

    #region Constructors

    public AchievementSessionTests()
    {
        _mockRepository = new Mock<IAchievementProgressRepository>();
        _mockPlatform = new Mock<IAchievementPlatform>();
        _mockOnEnded = new Mock<Action>();
        SetupSave(succeeds: true);
        SetupPlatform(succeeds: true);

        _session = new AchievementSession(PlayerId, _entries, _mockRepository.Object, _mockPlatform.Object, Mock.Of<IServiceProvider>(),
            NullLogger.Instance, _mockOnEnded.Object);
        _session.OnAchievementEvent += _events.Add;
    }

    #endregion

    #region ProcessEventAsync

    [Fact]
    public async Task ProcessEventAsync_NullEvent_ThrowsArgumentNullException()
    {
        // Arrange/Act/Assert
        await Assert.ThrowsAsync<ArgumentNullException>(async () => await _session.ProcessEventAsync(null!, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ProcessEventAsync_SessionEnded_ReturnsInvalidRequest()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(1)));
        await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Act
        var output = await ProcessAsync();

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
        Assert.Empty(_savedStates);
    }

    [Fact]
    public async Task ProcessEventAsync_RequirementMet_SavesCompletionBeforeRaisingEvents()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)));
        var wasSavedWhenRaised = false;
        _session.OnAchievementEvent += _ => wasSavedWhenRaised = _savedStates[achievement.Id].CompletedTime.HasValue;

        // Act
        var output = await ProcessAsync();

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.True(wasSavedWhenRaised);
        Assert.Collection(_events,
            e => Assert.IsType<AchievementProgressUpdatedEvent>(e),
            e => Assert.IsType<AchievementCompletedEvent>(e));
    }

    [Fact]
    public async Task ProcessEventAsync_RequirementNotMet_SavesProgressAndRaisesItInEvent()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(4)));

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(1, GetValue(_savedStates[achievement.Id]));
        Assert.Null(_savedStates[achievement.Id].CompletedTime);
        var updatedEvent = Assert.IsType<AchievementProgressUpdatedEvent>(Assert.Single(_events));
        Assert.Same(achievement, updatedEvent.Achievement);
        Assert.Equal(0.25f, updatedEvent.ProgressionState.GetProgress());
    }

    [Fact]
    public async Task ProcessEventAsync_OneOfTwoRequirementsMet_DoesNotComplete()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1), new TestRequirement(1, target: "boss")));

        // Act
        await ProcessAsync();

        // Assert
        Assert.Null(_savedStates[achievement.Id].CompletedTime);
        Assert.Equal(0.5f, _savedStates[achievement.Id].GetProgress());
    }

    [Fact]
    public async Task ProcessEventAsync_EventChangesNoProgress_DoesNotSaveOrRaiseEvents()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(4, target: "boss")));

        // Act
        var output = await ProcessAsync();

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Empty(_events);
        _mockRepository.Verify(repository => repository.SaveProgressAsync(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<AchievementProgressionState>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessEventAsync_RequirementsAlreadyMetByLoweredTarget_Completes()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(2, initialValue: 3)));

        // Act
        await ProcessAsync();

        // Assert
        Assert.NotNull(_savedStates[achievement.Id].CompletedTime);
        Assert.IsType<AchievementCompletedEvent>(Assert.Single(_events));
    }

    [Fact]
    public async Task ProcessEventAsync_AchievementAlreadyCompleted_DoesNotCompleteAgain()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(1)));
        await ProcessAsync();
        _events.Clear();

        // Act
        await ProcessAsync();

        // Assert
        Assert.Empty(_events);
    }

    [Fact]
    public async Task ProcessEventAsync_PrerequisiteCompleted_UnlocksDependentWithInitialProgress()
    {
        // Arrange
        var prerequisite = AddAchievement(new TestAchievement(new TestRequirement(1)));
        var dependent = AddAchievement(new TestAchievement(new TestRequirement(1000, initialValue: 600)) { PrerequisiteAchievementIds = [prerequisite.Id] }, unlocked: false);

        // Act
        await ProcessAsync();

        // Assert
        Assert.True(_savedStates[dependent.Id].Unlocked);
        Assert.Equal(600, GetValue(_savedStates[dependent.Id]));
        Assert.Same(dependent, Assert.Single(_events.OfType<AchievementUnlockedEvent>()).Achievement);
    }

    [Fact]
    public async Task ProcessEventAsync_OneOfTwoPrerequisitesCompleted_KeepsDependentLocked()
    {
        // Arrange
        var first = AddAchievement(new TestAchievement(new TestRequirement(1)));
        var second = AddAchievement(new TestAchievement(new TestRequirement(5)));
        var dependent = AddAchievement(new TestAchievement(new TestRequirement(1)) { PrerequisiteAchievementIds = [first.Id, second.Id] }, unlocked: false);

        // Act
        await ProcessAsync();

        // Assert
        Assert.False(GetState(dependent).Unlocked);
        Assert.Equal(0, GetValue(GetState(dependent)));
    }

    [Fact]
    public async Task ProcessEventAsync_DependentUnlockedEarlierInSession_CompletesDependent()
    {
        // Arrange
        var prerequisite = AddAchievement(new TestAchievement(new TestRequirement(1)));
        var dependent = AddAchievement(new TestAchievement(new TestRequirement(1)) { PrerequisiteAchievementIds = [prerequisite.Id] }, unlocked: false);
        await ProcessAsync();

        // Act
        await ProcessAsync();

        // Assert
        Assert.NotNull(_savedStates[dependent.Id].CompletedTime);
    }

    [Fact]
    public async Task ProcessEventAsync_SaveFails_ReturnsErrorAndKeepsPreviousProgress()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)));
        SetupSave(succeeds: false);

        // Act
        var output = await ProcessAsync();

        // Assert
        Assert.False(output.IsSuccessful);
        Assert.Equal(0, GetValue(GetState(achievement)));
        Assert.Null(GetState(achievement).CompletedTime);
        Assert.Empty(_events);
    }

    [Fact]
    public async Task ProcessEventAsync_ReportedAgainAfterFailedSave_SavesCompletion()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)));
        SetupSave(succeeds: false);
        await ProcessAsync();
        SetupSave(succeeds: true);

        // Act
        await ProcessAsync();

        // Assert
        Assert.NotNull(_savedStates[achievement.Id].CompletedTime);
    }

    [Fact]
    public async Task ProcessEventAsync_PlatformFails_SucceedsAndKeepsCompletionPending()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)));
        SetupPlatform(succeeds: false);

        // Act
        var output = await ProcessAsync();

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.NotNull(_savedStates[achievement.Id].CompletedTime);
        Assert.True(_savedStates[achievement.Id].IsSyncPending);
        Assert.False(Assert.Single(_events.OfType<AchievementSyncFailedEvent>()).Output.IsSuccessful);
    }

    [Fact]
    public async Task ProcessEventAsync_CompletionPendingFromFailedSync_SendsItWithNextCompletion()
    {
        // Arrange
        var first = AddAchievement(new TestAchievement(new TestRequirement(1)));
        AddAchievement(new TestAchievement(new TestRequirement(2)));
        SetupPlatform(succeeds: false);
        await ProcessAsync();
        SetupPlatform(succeeds: true);

        // Act
        await ProcessAsync();

        // Assert
        Assert.False(_savedStates[first.Id].IsSyncPending);
        Assert.NotNull(_savedStates[first.Id].CompletedTime);
    }

    [Fact]
    public async Task ProcessEventAsync_NothingCompleted_DoesNotUpdatePlatform()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));

        // Act
        await ProcessAsync();

        // Assert
        Assert.True(_savedStates[achievement.Id].IsSyncPending);
        VerifyPlatformUpdates(achievement, Times.Never());
    }

    [Fact]
    public async Task ProcessEventAsync_OneAchievementCompleted_LeavesOtherProgressForEndOfSession()
    {
        // Arrange
        var completed = AddAchievement(new TestAchievement(new TestRequirement(1)));
        var inProgress = AddAchievement(new TestAchievement(new TestRequirement(5)));

        // Act
        await ProcessAsync();

        // Assert
        VerifyPlatformUpdates(completed, Times.Once());
        VerifyPlatformUpdates(inProgress, Times.Never());
        Assert.True(_savedStates[inProgress.Id].IsSyncPending);
    }

    [Theory]
    [InlineData(AchievementSessionCompletionBehavior.OnSuccess)]
    [InlineData(AchievementSessionCompletionBehavior.OnFailure)]
    [InlineData(AchievementSessionCompletionBehavior.OnFinished)]
    public async Task ProcessEventAsync_CountsAtEndOfSession_ShowsProgressWithoutCompletingOrSaving(AchievementSessionCompletionBehavior behavior)
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)) { SessionPolicy = CreatePolicy(behavior) });

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(1, GetValue(GetState(achievement)));
        Assert.Null(GetState(achievement).CompletedTime);
        Assert.IsType<AchievementProgressUpdatedEvent>(Assert.Single(_events));
        Assert.Empty(_savedStates);
    }

    [Fact]
    public async Task ProcessEventAsync_ProgressOnlyKeptForSession_DoesNotSaveUntilCompleted()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(2))
        {
            SessionPolicy = CreatePolicy(AchievementSessionCompletionBehavior.Immediate, AchievementSessionPersistenceMode.PerSession)
        });

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(1, GetValue(GetState(achievement)));
        Assert.Empty(_savedStates);
    }

    [Theory]
    [InlineData(AchievementMilestoneInterval.None, new int[0])]
    [InlineData(AchievementMilestoneInterval.TenPercent, new[] { 10, 20, 30, 40, 50, 60, 70, 80, 90 })]
    [InlineData(AchievementMilestoneInterval.TwentyFivePercent, new[] { 25, 50, 75 })]
    [InlineData(AchievementMilestoneInterval.FiftyPercent, new[] { 50 })]
    public async Task ProcessEventAsync_MilestoneInterval_RaisesEachMilestoneOnceBeforeCompletion(AchievementMilestoneInterval interval, int[] expectedPercentages)
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(40)) { MilestoneInterval = interval });

        // Act
        for (var i = 0; i < 40; i++)
        {
            await ProcessAsync();
        }

        // Assert
        Assert.Equal(expectedPercentages, _events.OfType<AchievementMilestoneReachedEvent>().Select(e => e.Percentage));
        Assert.Single(_events.OfType<AchievementCompletedEvent>());
    }

    [Fact]
    public async Task ProcessEventAsync_SeveralMilestonesPassedAtOnce_RaisesOnlyTheHighest()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(1), new TestRequirement(3), new TestRequirement(1, target: "boss")) { MilestoneInterval = AchievementMilestoneInterval.TenPercent });

        // Act
        await ProcessAsync();

        // Assert
        Assert.Equal(40, Assert.Single(_events.OfType<AchievementMilestoneReachedEvent>()).Percentage);
    }

    [Fact]
    public async Task ProcessEventAsync_SecretAchievement_DoesNotRaiseMilestones()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(2)) { MilestoneInterval = AchievementMilestoneInterval.FiftyPercent, Visibility = AchievementVisibility.Secret });

        // Act
        await ProcessAsync();

        // Assert
        Assert.IsType<AchievementProgressUpdatedEvent>(Assert.Single(_events));
    }

    [Fact]
    public async Task ProcessEventAsync_StartsPastMilestone_DoesNotRaiseItAgain()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(1000, initialValue: 600)) { MilestoneInterval = AchievementMilestoneInterval.FiftyPercent });

        // Act
        await ProcessAsync();

        // Assert
        Assert.IsType<AchievementProgressUpdatedEvent>(Assert.Single(_events));
    }

    [Theory]
    [InlineData(AchievementSessionCompletionBehavior.OnSuccess, AchievementSessionPersistenceMode.Always)]
    [InlineData(AchievementSessionCompletionBehavior.Immediate, AchievementSessionPersistenceMode.PerSession)]
    public async Task ProcessEventAsync_ProgressCanStillBeLost_DoesNotRaiseMilestones(AchievementSessionCompletionBehavior behavior, AchievementSessionPersistenceMode mode)
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(2)) { MilestoneInterval = AchievementMilestoneInterval.FiftyPercent, SessionPolicy = CreatePolicy(behavior, mode) });

        // Act
        await ProcessAsync();

        // Assert
        Assert.IsType<AchievementProgressUpdatedEvent>(Assert.Single(_events));
    }
    #endregion

    #region GetAchievements

    [Fact]
    public void GetAchievements_LockedAndUnlocked_ReturnsBothWithTheirState()
    {
        // Arrange
        var unlocked = AddAchievement(new TestAchievement(new TestRequirement(1000, initialValue: 600)));
        var locked = AddAchievement(new TestAchievement(new TestRequirement(1)), unlocked: false);

        // Act
        var pairs = _session.GetAchievements();

        // Assert
        Assert.Collection(pairs,
            pair =>
            {
                Assert.Same(unlocked, pair.Achievement);
                Assert.Equal(0.6f, pair.ProgressionState.GetProgress());
            },
            pair =>
            {
                Assert.Same(locked, pair.Achievement);
                Assert.False(pair.ProgressionState.Unlocked);
            });
    }

    #endregion

    #region EndAsync

    [Theory]
    [InlineData(AchievementSessionCompletionBehavior.OnSuccess, AchievementSessionResult.Succeeded, true)]
    [InlineData(AchievementSessionCompletionBehavior.OnSuccess, AchievementSessionResult.Failed, false)]
    [InlineData(AchievementSessionCompletionBehavior.OnSuccess, AchievementSessionResult.Abandoned, false)]
    [InlineData(AchievementSessionCompletionBehavior.OnFailure, AchievementSessionResult.Succeeded, false)]
    [InlineData(AchievementSessionCompletionBehavior.OnFailure, AchievementSessionResult.Failed, true)]
    [InlineData(AchievementSessionCompletionBehavior.OnFailure, AchievementSessionResult.Abandoned, false)]
    [InlineData(AchievementSessionCompletionBehavior.OnFinished, AchievementSessionResult.Succeeded, true)]
    [InlineData(AchievementSessionCompletionBehavior.OnFinished, AchievementSessionResult.Failed, true)]
    [InlineData(AchievementSessionCompletionBehavior.OnFinished, AchievementSessionResult.Abandoned, false)]
    public async Task EndAsync_RequirementsMet_CompletesWhenPolicyMatchesResult(AchievementSessionCompletionBehavior behavior, AchievementSessionResult result, bool isCompleted)
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(1)) { SessionPolicy = CreatePolicy(behavior) });
        await ProcessAsync();

        // Act
        await _session.EndAsync(result, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(isCompleted, GetState(achievement).CompletedTime.HasValue);
        Assert.Equal(isCompleted, _savedStates.ContainsKey(achievement.Id));
        Assert.Equal(isCompleted, _events.OfType<AchievementCompletedEvent>().Any());
    }

    [Theory]
    [InlineData(AchievementSessionResult.Succeeded)]
    [InlineData(AchievementSessionResult.Failed)]
    [InlineData(AchievementSessionResult.Abandoned)]
    public async Task EndAsync_ImmediateProgress_KeepsItForEveryResult(AchievementSessionResult result)
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        await ProcessAsync();

        // Act
        await _session.EndAsync(result, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, GetValue(_savedStates[achievement.Id]));
        Assert.Equal(1, GetValue(GetState(achievement)));
    }

    [Fact]
    public async Task EndAsync_SeveralAchievementsMet_SavesAllOfThem()
    {
        // Arrange
        var policy = CreatePolicy(AchievementSessionCompletionBehavior.OnSuccess);
        var first = AddAchievement(new TestAchievement(new TestRequirement(1)) { SessionPolicy = policy });
        var second = AddAchievement(new TestAchievement(new TestRequirement(1)) { SessionPolicy = policy });
        await ProcessAsync();

        // Act
        await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Assert
        Assert.NotNull(_savedStates[first.Id].CompletedTime);
        Assert.NotNull(_savedStates[second.Id].CompletedTime);
    }

    [Fact]
    public async Task EndAsync_PolicyWithoutPersistenceMode_KeepsPartialProgress()
    {
        // Arrange
        var policy = new AchievementSessionPolicy { CompletionBehavior = AchievementSessionCompletionBehavior.OnSuccess };
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)) { SessionPolicy = policy });
        await ProcessAsync();

        // Act
        await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(1, GetValue(_savedStates[achievement.Id]));
    }

    [Theory]
    [InlineData(AchievementSessionPersistenceMode.Always, AchievementSessionResult.Succeeded, 1)]
    [InlineData(AchievementSessionPersistenceMode.Always, AchievementSessionResult.Failed, 0)]
    [InlineData(AchievementSessionPersistenceMode.PerSession, AchievementSessionResult.Succeeded, 0)]
    public async Task EndAsync_PartialProgressThatCountsOnSuccess_KeepsExpectedProgress(AchievementSessionPersistenceMode mode, AchievementSessionResult result, int expectedValue)
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)) { SessionPolicy = CreatePolicy(AchievementSessionCompletionBehavior.OnSuccess, mode) });
        await ProcessAsync();

        // Act
        await _session.EndAsync(result, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectedValue, GetValue(GetState(achievement)));
        Assert.Equal(expectedValue > 0, _savedStates.ContainsKey(achievement.Id));
    }

    [Fact]
    public async Task EndAsync_PrerequisiteCompletedByResult_UnlocksDependent()
    {
        // Arrange
        var prerequisite = AddAchievement(new TestAchievement(new TestRequirement(1)) { SessionPolicy = CreatePolicy(AchievementSessionCompletionBehavior.OnFinished) });
        var dependent = AddAchievement(new TestAchievement(new TestRequirement(1)) { PrerequisiteAchievementIds = [prerequisite.Id] }, unlocked: false);
        await ProcessAsync();

        // Act
        await _session.EndAsync(AchievementSessionResult.Failed, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(_savedStates[dependent.Id].Unlocked);
    }

    [Fact]
    public async Task EndAsync_ProgressNotSentYet_UpdatesPlatform()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        await ProcessAsync();

        // Act
        await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Assert
        VerifyPlatformUpdates(achievement, Times.Once());
        Assert.False(_savedStates[achievement.Id].IsSyncPending);
    }

    [Fact]
    public async Task EndAsync_SaveFails_ReturnsErrorAndStaysActive()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(1)) { SessionPolicy = CreatePolicy(AchievementSessionCompletionBehavior.OnSuccess) });
        await ProcessAsync();
        SetupSave(succeeds: false);

        // Act
        var output = await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Assert
        Assert.False(output.IsSuccessful);
        Assert.True(_session.IsActive);
        _mockOnEnded.Verify(onEnded => onEnded(), Times.Never);
    }

    [Fact]
    public async Task EndAsync_AlreadyEnded_ReturnsInvalidRequest()
    {
        // Arrange
        await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Act
        var output = await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(OutputStatus.InvalidRequest, output.StatusCode.Status);
        _mockOnEnded.Verify(onEnded => onEnded(), Times.Once);
    }

    [Theory]
    [InlineData(AchievementSessionResult.Succeeded, new[] { 40 })]
    [InlineData(AchievementSessionResult.Failed, new int[0])]
    [InlineData(AchievementSessionResult.Abandoned, new int[0])]
    public async Task EndAsync_SeveralMilestonesPassedInSession_RaisesHighestOnceIfProgressCounts(AchievementSessionResult result, int[] expectedPercentages)
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(10, initialValue: 1)) { MilestoneInterval = AchievementMilestoneInterval.TenPercent, SessionPolicy = CreatePolicy(AchievementSessionCompletionBehavior.OnSuccess) });
        for (var i = 0; i < 3; i++)
        {
            await ProcessAsync();
        }

        // Act
        await _session.EndAsync(result, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(expectedPercentages, _events.OfType<AchievementMilestoneReachedEvent>().Select(e => e.Percentage));
    }

    #endregion

    #region DisposeAsync

    [Fact]
    public async Task DisposeAsync_ActiveSession_EndsItAsAbandoned()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(1)) { SessionPolicy = CreatePolicy(AchievementSessionCompletionBehavior.OnFinished) });
        await ProcessAsync();

        // Act
        await _session.DisposeAsync();

        // Assert
        Assert.False(_session.IsActive);
        Assert.Empty(_savedStates);
        _mockOnEnded.Verify(onEnded => onEnded(), Times.Once);
    }

    [Fact]
    public async Task DisposeAsync_EndedSession_DoesNotEndItAgain()
    {
        // Arrange
        await _session.EndAsync(AchievementSessionResult.Succeeded, TestContext.Current.CancellationToken);

        // Act
        await _session.DisposeAsync();

        // Assert
        _mockOnEnded.Verify(onEnded => onEnded(), Times.Once);
    }

    #endregion

    #region SyncAsync

    [Fact]
    public async Task SyncAsync_NothingPending_DoesNotUpdatePlatform()
    {
        // Arrange
        AddAchievement(new TestAchievement(new TestRequirement(5)));

        // Act
        await _session.SyncAsync(completedOnly: false, TestContext.Current.CancellationToken);

        // Assert
        _mockPlatform.Verify(platform => platform.UpdateAchievementProgressAsync(It.IsAny<IReadOnlyCollection<AchievementStatePair>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SyncAsync_ProgressChangesWhileSending_KeepsNewProgressPending()
    {
        // Arrange
        var achievement = AddAchievement(new TestAchievement(new TestRequirement(5)));
        await ProcessAsync();
        _mockPlatform.Setup(platform => platform.UpdateAchievementProgressAsync(It.IsAny<IReadOnlyCollection<AchievementStatePair>>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await ProcessAsync();
                return Out.Success();
            });

        // Act
        await _session.SyncAsync(completedOnly: false, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(2, GetValue(_savedStates[achievement.Id]));
        Assert.True(_savedStates[achievement.Id].IsSyncPending);
    }

    [Fact]
    public async Task SyncAsync_SeveralPending_SendsThemInOneUpdate()
    {
        // Arrange
        var first = AddAchievement(new TestAchievement(new TestRequirement(5)));
        var second = AddAchievement(new TestAchievement(new TestRequirement(5)));
        await ProcessAsync();

        // Act
        await _session.SyncAsync(completedOnly: false, TestContext.Current.CancellationToken);

        // Assert
        _mockPlatform.Verify(platform => platform.UpdateAchievementProgressAsync(It.Is<IReadOnlyCollection<AchievementStatePair>>(pairs => pairs.Count == 2), It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(_savedStates[first.Id].IsSyncPending);
        Assert.False(_savedStates[second.Id].IsSyncPending);
    }

    [Fact]
    public async Task SyncAsync_PlatformFails_KeepsAllPendingAndRaisesOneEvent()
    {
        // Arrange
        var first = AddAchievement(new TestAchievement(new TestRequirement(5)));
        var second = AddAchievement(new TestAchievement(new TestRequirement(5)));
        await ProcessAsync();
        SetupPlatform(succeeds: false);

        // Act
        await _session.SyncAsync(completedOnly: false, TestContext.Current.CancellationToken);

        // Assert
        Assert.True(_savedStates[first.Id].IsSyncPending);
        Assert.True(_savedStates[second.Id].IsSyncPending);
        Assert.Equal([first, second], Assert.Single(_events.OfType<AchievementSyncFailedEvent>()).Achievements.Select(pair => pair.Achievement));
    }

    #endregion

    #region Helpers

    private TestAchievement AddAchievement(TestAchievement achievement, bool unlocked = true)
    {
        _entries.Add(new AchievementEntry(achievement, new AchievementProgressionState
        {
            AchievementId = achievement.Id,
            Unlocked = unlocked,
            Progressions = achievement.Requirements.ToDictionary(requirement => requirement.Id, requirement => requirement.GetInitialProgressState())
        }));

        return achievement;
    }

    private ValueTask<Output> ProcessAsync()
        => _session.ProcessEventAsync(new TestProgressEvent(), TestContext.Current.CancellationToken);

    private AchievementProgressionState GetState(TestAchievement achievement)
        => _session.GetAchievements().Single(pair => pair.Achievement == achievement).ProgressionState;

    private static int GetValue(AchievementProgressionState state)
        => ((IncrementalProgress)state.Progressions.Values.Single()).CurrentValue;

    private static AchievementSessionPolicy CreatePolicy(AchievementSessionCompletionBehavior behavior, AchievementSessionPersistenceMode mode = AchievementSessionPersistenceMode.Always)
        => new() { CompletionBehavior = behavior, PersistenceMode = mode };

    private void SetupSave(bool succeeds)
        => _mockRepository.Setup(repository => repository.SaveProgressAsync(PlayerId, It.IsAny<IReadOnlyCollection<AchievementProgressionState>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, IReadOnlyCollection<AchievementProgressionState> states, CancellationToken _) =>
            {
                if (!succeeds)
                {
                    return Out.InvalidRequest("The disk is full.");
                }

                foreach (var state in states)
                {
                    _savedStates[state.AchievementId] = state;
                }

                return Out.Success();
            });

    private void SetupPlatform(bool succeeds)
        => _mockPlatform.Setup(platform => platform.UpdateAchievementProgressAsync(It.IsAny<IReadOnlyCollection<AchievementStatePair>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(succeeds ? Out.Success() : Out.InvalidRequest("Offline."));

    private void VerifyPlatformUpdates(TestAchievement achievement, Times times)
        => _mockPlatform.Verify(platform => platform.UpdateAchievementProgressAsync(It.Is<IReadOnlyCollection<AchievementStatePair>>(pairs => pairs.Any(pair => pair.Achievement == achievement)), It.IsAny<CancellationToken>()), times);

    #endregion
}
