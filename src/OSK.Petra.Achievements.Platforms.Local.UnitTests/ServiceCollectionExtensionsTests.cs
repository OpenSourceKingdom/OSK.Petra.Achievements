using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using OSK.Petra.Achievements.Platforms.Local.Internal.Services;
using OSK.Petra.Achievements.Platforms.Local.Options;
using OSK.Petra.Achievements.Platforms.Local.UnitTests._Helpers;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.Platforms.Local.UnitTests;

public class ServiceCollectionExtensionsTests
{
    #region Variables

    private readonly ServiceCollection _services;

    #endregion

    #region Constructors

    public ServiceCollectionExtensionsTests()
    {
        _services = new ServiceCollection();
        _services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        _services.AddSingleton(Mock.Of<IAchievementDefinitionProvider>());
    }

    #endregion

    #region AddLocalAchievementStorage

    [Fact]
    public void AddLocalAchievementStorage_AfterAchievements_ReplacesInMemoryRepository()
    {
        // Arrange
        _services.AddAchievementSystem();

        // Act
        _services.AddLocalAchievementStorage("saves");

        // Assert
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<LocalAchievementProgressRepository>(provider.GetRequiredService<IAchievementProgressRepository>());
    }

    [Fact]
    public void AddLocalAchievementStorage_BeforeAchievements_IsKept()
    {
        // Arrange

        // Act
        _services.AddLocalAchievementStorage("saves");

        // Assert
        _services.AddAchievementSystem();
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<LocalAchievementProgressRepository>(provider.GetRequiredService<IAchievementProgressRepository>());
    }

    [Fact]
    public void AddLocalAchievementStorage_CustomProgressType_RegistersItWithDefaults()
    {
        // Arrange

        // Act
        _services.AddLocalAchievementStorage("saves", options => options.AddProgressType<DistanceProgress>("distance"));

        // Assert
        using var provider = _services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<LocalAchievementOptions>>().Value;
        Assert.Equal("saves", options.DirectoryPath);
        Assert.Equal(["incremental", "distance"], options.ProgressTypes.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void AddLocalAchievementStorage_BlankDirectory_ThrowsArgumentException(string? directoryPath)
    {
        // Arrange/Act/Assert
        Assert.Throws<ArgumentException>(() => _services.AddLocalAchievementStorage(directoryPath!));
    }

    #endregion
}
