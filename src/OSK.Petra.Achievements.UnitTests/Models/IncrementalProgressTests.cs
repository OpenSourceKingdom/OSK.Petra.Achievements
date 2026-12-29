using OSK.Petra.Achievements.Models;

namespace OSK.Petra.Achievements.UnitTests.Models;

public class IncrementalProgressTests
{
    #region GetProgress

    [Theory]
    [InlineData(0, 10, 2, 0f)]
    [InlineData(29, 100, 2, 0.29f)]
    [InlineData(999, 1000, 2, 0.99f)]
    [InlineData(999, 1000, 3, 0.999f)]
    [InlineData(1000, 1000, 2, 1f)]
    [InlineData(5, 0, 2, 1f)]
    [InlineData(-5, 10, 2, 0f)]
    public void GetProgress_CurrentAndTargetValue_ReturnsProgressRoundedDown(int currentValue, int targetValue, int decimals, float expected)
    {
        // Arrange
        var progress = new IncrementalProgress { CurrentValue = currentValue, TargetValue = targetValue };

        // Act
        var result = progress.GetProgress(decimals);

        // Assert
        Assert.Equal(expected, result);
    }

    #endregion
}
