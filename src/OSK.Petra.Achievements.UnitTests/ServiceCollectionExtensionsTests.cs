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
    public void AddAchievements_NoRepositoryRegistered_ResolvesServiceWithInMemoryRepository()
    {
        // Arrange

        // Act
        _services.AddAchievements();

        // Assert
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<AchievementService>(provider.GetRequiredService<IAchievementService>());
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

    #endregion
}
