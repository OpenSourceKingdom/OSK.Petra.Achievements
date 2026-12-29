using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.UnitTests.Models;

public class AchievementProgressionStateTests
{
    #region GetProgress

    [Fact]
    public void GetProgress_NoProgressions_ReturnsZero()
    {
        // Arrange
        var state = CreateState();

        // Act
        var result = state.GetProgress();

        // Assert
        Assert.Equal(0, result);
    }

    [Fact]
    public void GetProgress_CompletedWithUnmetRequirement_ReturnsOne()
    {
        // Arrange
        var state = CreateState((1, 10)) with { CompletedTime = DateTimeOffset.UnixEpoch };

        // Act
        var result = state.GetProgress();

        // Assert
        Assert.Equal(1, result);
    }

    [Fact]
    public void GetProgress_AllRequirementsMet_ReturnsOne()
    {
        // Arrange
        var state = CreateState((3, 3), (7, 7));

        // Act
        var result = state.GetProgress();

        // Assert
        Assert.Equal(1, result);
    }

    [Fact]
    public void GetProgress_SeveralRequirements_ReturnsAverage()
    {
        // Arrange
        var state = CreateState((1, 1), (1, 2), (0, 5));

        // Act
        var result = state.GetProgress();

        // Assert
        Assert.Equal(0.5f, result);
    }

    [Fact]
    public void GetProgress_RequirementsThatRoundDown_DoesNotLosePrecision()
    {
        // Arrange
        var state = CreateState((2, 3), (1, 3));

        // Act
        var result = state.GetProgress();

        // Assert
        Assert.Equal(0.5f, result);
    }

    [Fact]
    public void GetProgress_AlmostComplete_ReturnsLessThanOne()
    {
        // Arrange
        var state = CreateState((999_999, 1_000_000), (1, 1));

        // Act
        var result = state.GetProgress();

        // Assert
        Assert.Equal(0.99f, result);
    }

    #endregion

    #region Helpers

    private static AchievementProgressionState CreateState(params (int Current, int Target)[] values)
        => new()
        {
            AchievementId = Guid.NewGuid(),
            Unlocked = true,
            Progressions = values.ToDictionary(_ => Guid.NewGuid(), value => (IAchievementProgress)new IncrementalProgress { CurrentValue = value.Current, TargetValue = value.Target })
        };

    #endregion
}
