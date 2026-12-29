using OSK.Operations.Outputs;
using OSK.Operations.Outputs.Models;
using OSK.Petra.Achievements.Models;
using OSK.Petra.Achievements.Ports;

namespace OSK.Petra.Achievements.UnitTests._Helpers;

public class TestPlatform(IAchievementDefinitionProvider definitionProvider) : IAchievementPlatform, IDisposable
{
    #region Variables

    public IAchievementDefinitionProvider DefinitionProvider => definitionProvider;

    public bool IsDisposed { get; private set; }

    #endregion

    #region IAchievementPlatform

    public AchievementPlatformName Name => AchievementPlatformName.Steam;

    public Task<Output> InitializeAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Out.Success());

    public Task<Output<IReadOnlyCollection<AchievementProgressionState>>> GetProgressAsync(IReadOnlyCollection<IAchievementDefinition> achievements, CancellationToken cancellationToken = default)
        => Task.FromResult(Out.Success<IReadOnlyCollection<AchievementProgressionState>>([]));

    public Task<Output> UpdateAchievementProgressAsync(IReadOnlyCollection<AchievementStatePair> achievements, CancellationToken cancellationToken = default)
        => Task.FromResult(Out.Success());

    #endregion

    #region IDisposable

    public void Dispose() => IsDisposed = true;

    #endregion
}
