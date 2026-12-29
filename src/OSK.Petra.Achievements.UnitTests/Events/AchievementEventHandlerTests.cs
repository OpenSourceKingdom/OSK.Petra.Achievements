using Moq;
using OSK.Messages.Abstractions;
using OSK.Operations.Outputs;
using OSK.Petra.Achievements.Events;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Achievements.UnitTests._Helpers;

namespace OSK.Petra.Achievements.UnitTests.Events;

public class AchievementEventHandlerTests
{
    #region Variables

    private readonly Mock<IAchievementSystem> _mockSystem;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly AchievementEventHandler _handler;

    #endregion

    #region Constructors

    public AchievementEventHandlerTests()
    {
        _mockSystem = new Mock<IAchievementSystem>();
        _mockSystem.Setup(system => system.ProcessEventAsync(It.IsAny<IAchievementProgressEvent>(), It.IsAny<CancellationToken>())).ReturnsAsync(Out.Success());
        _mockServiceProvider = new Mock<IServiceProvider>();
        _mockServiceProvider.Setup(provider => provider.GetService(typeof(IAchievementSystem))).Returns(_mockSystem.Object);

        _handler = new AchievementEventHandler();
    }

    #endregion

    #region ReceiveAsync

    [Fact]
    public async Task ReceiveAsync_ProgressEvent_SendsItToTheSystem()
    {
        // Arrange
        var progressEvent = new TestProgressEvent();

        // Act
        await _handler.ReceiveAsync(new MessageContext(progressEvent, _mockServiceProvider.Object));

        // Assert
        _mockSystem.Verify(system => system.ProcessEventAsync(progressEvent, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
