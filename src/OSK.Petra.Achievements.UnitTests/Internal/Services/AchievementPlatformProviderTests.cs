using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Options;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Achievements.UnitTests._Helpers;

namespace OSK.Petra.Achievements.UnitTests.Internal.Services;

public class AchievementPlatformProviderTests
{
    #region Variables

    private readonly AchievementOptions _options;
    private readonly List<IAchievementPlatformDescriptor> _descriptors;
    private readonly IAchievementDefinitionProvider _definitionProvider;
    private readonly Mock<IServiceProvider> _mockServices;
    private readonly Mock<ILogger<AchievementPlatformProvider>> _mockLogger;
    private readonly AchievementPlatformProvider _provider;

    #endregion

    #region Constructors

    public AchievementPlatformProviderTests()
    {
        _options = new AchievementOptions { Platform = AchievementPlatformName.Steam };
        _descriptors = [new TestPlatformDescriptor()];
        _definitionProvider = Mock.Of<IAchievementDefinitionProvider>();
        _mockServices = new Mock<IServiceProvider>();
        _mockServices.Setup(services => services.GetService(typeof(IAchievementDefinitionProvider))).Returns(_definitionProvider);
        _mockLogger = new Mock<ILogger<AchievementPlatformProvider>>();
        _mockLogger.Setup(logger => logger.IsEnabled(It.IsAny<LogLevel>())).Returns(true);

        _provider = new AchievementPlatformProvider(_descriptors, _mockServices.Object, new OptionsWrapper<AchievementOptions>(_options), _mockLogger.Object);
    }

    #endregion

    #region GetPlatform

    [Fact]
    public void GetPlatform_NoPlatformChosen_ReturnsNullWithoutError()
    {
        // Arrange
        _options.Platform = null;

        // Act
        var platform = _provider.GetPlatform("player-1");

        // Assert
        Assert.Null(platform);
        VerifyErrors(Times.Never());
    }

    [Fact]
    public void GetPlatform_ChosenPlatformRegistered_CreatesItWithServices()
    {
        // Arrange

        // Act
        var platform = _provider.GetPlatform("player-1");

        // Assert
        Assert.Same(_definitionProvider, Assert.IsType<TestPlatform>(platform).DefinitionProvider);
        VerifyErrors(Times.Never());
    }

    [Fact]
    public void GetPlatform_CalledAgain_ReturnsSamePlatform()
    {
        // Arrange
        var first = _provider.GetPlatform("player-1");

        // Act
        var second = _provider.GetPlatform("player-2");

        // Assert
        Assert.NotNull(second);
        Assert.Same(first, second);
    }

    [Fact]
    public void GetPlatform_OtherPlatformsRegistered_DoesNotUseTheirTypes()
    {
        // Arrange
        var mockOther = new Mock<IAchievementPlatformDescriptor>();
        mockOther.Setup(descriptor => descriptor.PlatformName).Returns(AchievementPlatformName.AppleGameCenter);
        _descriptors.Add(mockOther.Object);

        // Act
        var platform = _provider.GetPlatform("player-1");

        // Assert
        Assert.IsType<TestPlatform>(platform);
        mockOther.Verify(descriptor => descriptor.AchievementPlatformType, Times.Never);
    }

    [Fact]
    public void GetPlatform_ChosenPlatformNotRegistered_LogsErrorAndReturnsNull()
    {
        // Arrange
        _options.Platform = AchievementPlatformName.GooglePlay;

        // Act
        var platform = _provider.GetPlatform("player-1");

        // Assert
        Assert.Null(platform);
        VerifyErrors(Times.Once());
    }

    [Fact]
    public void GetPlatform_PlatformCannotBeCreated_LogsErrorAndReturnsNull()
    {
        // Arrange
        _mockServices.Setup(services => services.GetService(typeof(IAchievementDefinitionProvider))).Throws<DllNotFoundException>();

        // Act
        var platform = _provider.GetPlatform("player-1");

        // Assert
        Assert.Null(platform);
        VerifyErrors(Times.Once());
    }

    #endregion

    #region Dispose

    [Fact]
    public void Dispose_PlatformCreated_DisposesIt()
    {
        // Arrange
        var platform = Assert.IsType<TestPlatform>(_provider.GetPlatform("player-1"));

        // Act
        _provider.Dispose();

        // Assert
        Assert.True(platform.IsDisposed);
    }

    #endregion

    #region Helpers

    private void VerifyErrors(Times times)
        => _mockLogger.Verify(logger => logger.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);

    #endregion
}
