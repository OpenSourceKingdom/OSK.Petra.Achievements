using Microsoft.Extensions.Logging;
using Moq;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.UnitTests.Internal.Services;

public class InMemoryAchievementProgressRepositoryTests
{
    #region Variables

    private readonly Mock<ILogger<InMemoryAchievementProgressRepository>> _mockLogger;
    private readonly InMemoryAchievementProgressRepository _repository;

    #endregion

    #region Constructors

    public InMemoryAchievementProgressRepositoryTests()
    {
        _mockLogger = new Mock<ILogger<InMemoryAchievementProgressRepository>>();
        _mockLogger.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        _repository = new InMemoryAchievementProgressRepository(_mockLogger.Object);
    }

    #endregion

    #region InMemoryAchievementProgressRepository

    [Fact]
    public async Task InMemoryAchievementProgressRepository_ProgressSavedSeveralTimes_OnlyWarnsOnce()
    {
        // Arrange
        var state = new AchievementProgressionState { AchievementId = Guid.NewGuid() };

        // Act
        await _repository.SaveProgressAsync("player-1", [state], TestContext.Current.CancellationToken);
        await _repository.SaveProgressAsync("player-1", [state], TestContext.Current.CancellationToken);

        // Assert
        _mockLogger.Verify(logger => logger.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    #endregion

    #region GetProgressAsync

    [Fact]
    public async Task GetProgressAsync_NothingSavedForPlayer_ReturnsEmpty()
    {
        // Arrange
        await _repository.SaveProgressAsync("player-1", [new() { AchievementId = Guid.NewGuid() }], TestContext.Current.CancellationToken);

        // Act
        var output = await _repository.GetProgressAsync("player-2", TestContext.Current.CancellationToken);

        // Assert
        Assert.True(output.IsSuccessful);
        Assert.Empty(output.Data);
    }

    #endregion

    #region SaveProgressAsync

    [Fact]
    public async Task SaveProgressAsync_AchievementSavedBefore_ReplacesOnlyThatState()
    {
        // Arrange
        var original = new AchievementProgressionState { AchievementId = Guid.NewGuid() };
        var other = new AchievementProgressionState { AchievementId = Guid.NewGuid() };
        var updated = original with { Unlocked = true };
        await _repository.SaveProgressAsync("player-1", [original, other], TestContext.Current.CancellationToken);

        // Act
        await _repository.SaveProgressAsync("player-1", [updated], TestContext.Current.CancellationToken);

        // Assert
        var output = await _repository.GetProgressAsync("player-1", TestContext.Current.CancellationToken);
        Assert.Equal(2, output.Data.Count);
        Assert.Contains(updated, output.Data);
        Assert.Contains(other, output.Data);
    }

    #endregion
}
