using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.UnitTests;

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
        _services.AddSingleton(Mock.Of<IAchievementProvider>());
    }

    #endregion

    #region AddAchievements

    [Fact]
    public void AddAchievements_NoRepositoryRegistered_ResolvesSystemWithInMemoryRepository()
    {
        // Arrange

        // Act
        _services.AddAchievements();

        // Assert
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<AchievementSystem>(provider.GetRequiredService<IAchievementSystem>());
        Assert.IsType<InMemoryAchievementProgressRepository>(provider.GetRequiredService<IAchievementProgressRepository>());
    }

    [Fact]
    public void AddAchievements_RepositoryRegistered_KeepsIt()
    {
        // Arrange
        var repository = Mock.Of<IAchievementProgressRepository>();
        _services.AddSingleton(repository);

        // Act
        _services.AddAchievements();

        // Assert
        using var provider = _services.BuildServiceProvider();
        Assert.Same(repository, provider.GetRequiredService<IAchievementProgressRepository>());
    }

    [Fact]
    public void AddAchievements_PlatformRegistered_ProvidesItForPlayers()
    {
        // Arrange
        var platform = Mock.Of<IAchievementPlatform>();
        _services.AddSingleton(platform);

        // Act
        _services.AddAchievements();

        // Assert
        using var provider = _services.BuildServiceProvider();
        Assert.Same(platform, provider.GetRequiredService<IAchievementPlatformProvider>().GetPlatform("player-1"));
    }

    [Fact]
    public void AddAchievements_NoPlatformRegistered_ProvidesNoPlatform()
    {
        // Arrange

        // Act
        _services.AddAchievements();

        // Assert
        using var provider = _services.BuildServiceProvider();
        Assert.Null(provider.GetRequiredService<IAchievementPlatformProvider>().GetPlatform("player-1"));
    }

    [Fact]
    public void AddAchievements_PlatformProviderRegistered_KeepsIt()
    {
        // Arrange
        var platformProvider = Mock.Of<IAchievementPlatformProvider>();
        _services.AddSingleton(platformProvider);

        // Act
        _services.AddAchievements();

        // Assert
        using var provider = _services.BuildServiceProvider();
        Assert.Same(platformProvider, provider.GetRequiredService<IAchievementPlatformProvider>());
    }

    #endregion
}
