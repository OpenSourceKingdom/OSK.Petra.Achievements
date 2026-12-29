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

    private readonly Mock<IAchievementService> _mockService;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly AchievementEventHandler _handler;

    #endregion

    #region Constructors

    public AchievementEventHandlerTests()
    {
        _mockService = new Mock<IAchievementService>();
        _mockService.Setup(service => service.ProcessEventAsync(It.IsAny<IAchievementProgressEvent>(), It.IsAny<CancellationToken>())).ReturnsAsync(Out.Success());
        _mockServiceProvider = new Mock<IServiceProvider>();
        _mockServiceProvider.Setup(provider => provider.GetService(typeof(IAchievementService))).Returns(_mockService.Object);

        _handler = new AchievementEventHandler();
    }

    #endregion

    #region ReceiveAsync

    [Fact]
    public async Task ReceiveAsync_ProgressEvent_SendsItToTheService()
    {
        // Arrange
        var progressEvent = new TestProgressEvent();

        // Act
        await _handler.ReceiveAsync(new MessageContext(progressEvent, _mockServiceProvider.Object));

        // Assert
        _mockService.Verify(service => service.ProcessEventAsync(progressEvent, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion
}
