using System;

namespace OSK.Petra.Achievements.Internal;

internal static class ProgressRounding
{
    /// <summary>
    /// Rounds down the progress of something that isn't complete, so that it's never shown as 1.
    /// </summary>
    public static float RoundDownIncomplete(decimal progress, int decimals)
    {
        var scale = (decimal)Math.Pow(10, decimals);
        var steps = Math.Floor(progress * scale);

        return (float)(Math.Clamp(steps, 0, scale - 1) / scale);
    }
}
