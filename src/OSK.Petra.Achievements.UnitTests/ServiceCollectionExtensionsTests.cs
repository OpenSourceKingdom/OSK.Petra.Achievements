using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OSK.Petra.Achievements.Internal.Services;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;
using OSK.Petra.Achievements.UnitTests._Helpers;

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
        _services.AddSingleton(Mock.Of<IAchievementDefinitionProvider>());
    }

    #endregion

    #region AddAchievementSystem

    [Fact]
    public void AddAchievementSystem_NoRepositoryRegistered_ResolvesSystemWithInMemoryRepository()
    {
        // Arrange

        // Act
        _services.AddAchievementSystem();

        // Assert
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<AchievementSystem>(provider.GetRequiredService<IAchievementSystem>());
        Assert.IsType<InMemoryAchievementProgressRepository>(provider.GetRequiredService<IAchievementProgressRepository>());
    }

    [Fact]
    public void AddAchievementSystem_RepositoryRegistered_KeepsIt()
    {
        // Arrange
        var repository = Mock.Of<IAchievementProgressRepository>();
        _services.AddSingleton(repository);

        // Act
        _services.AddAchievementSystem();

        // Assert
        using var provider = _services.BuildServiceProvider();
        Assert.Same(repository, provider.GetRequiredService<IAchievementProgressRepository>());
    }


    [Fact]
    public void AddAchievementSystem_NoPlatformChosen_ProvidesNoPlatform()
    {
        // Arrange

        // Act
        _services.AddAchievementSystem();

        // Assert
        using var provider = _services.BuildServiceProvider();
        Assert.Null(provider.GetRequiredService<IAchievementPlatformProvider>().GetPlatform("player-1"));
    }

    [Fact]
    public void AddAchievementSystem_PlatformProviderRegistered_KeepsIt()
    {
        // Arrange
        var platformProvider = Mock.Of<IAchievementPlatformProvider>();
        _services.AddSingleton(platformProvider);

        // Act
        _services.AddAchievementSystem();

        // Assert
        using var provider = _services.BuildServiceProvider();
        Assert.Same(platformProvider, provider.GetRequiredService<IAchievementPlatformProvider>());
    }

    #endregion

    #region AddAchievementPlatform

    [Fact]
    public void AddAchievementPlatform_ChosenPlatform_ProvidesItForPlayers()
    {
        // Arrange
        _services.AddAchievementSystem(options => options.Platform = AchievementPlatformName.Steam);

        // Act
        _services.AddAchievementPlatform<TestPlatformDescriptor>();

        // Assert
        using var provider = _services.BuildServiceProvider(validateScopes: true);
        Assert.IsType<TestPlatform>(provider.GetRequiredService<IAchievementPlatformProvider>().GetPlatform("player-1"));
    }

    [Fact]
    public void AddAchievementPlatform_AddedTwice_RegistersItOnce()
    {
        // Arrange
        _services.AddAchievementPlatform<TestPlatformDescriptor>();

        // Act
        _services.AddAchievementPlatform<TestPlatformDescriptor>();

        // Assert
        Assert.Single(_services, service => service.ServiceType == typeof(IAchievementPlatformDescriptor));
    }

    #endregion
}
