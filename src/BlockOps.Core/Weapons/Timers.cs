namespace BlockOps.Core.Weapons;

/// <summary>Timers that count down by the frame time, such as the cooldowns of the weapons.</summary>
internal static class Timers
{
    /// <summary>
    /// Time left that counts as none. Counting a timer down by the frame time leaves float rounding errors of a few
    /// nanoseconds, which would make a 6-frame interval last 7 frames.
    /// </summary>
    private const float Tolerance = 1e-4f;

    /// <summary>Time left on a timer after <paramref name="delta"/> more seconds, down to 0.</summary>
    public static float CountDown(float timeLeft, float delta) => timeLeft - delta > Tolerance ? timeLeft - delta : 0;
}
