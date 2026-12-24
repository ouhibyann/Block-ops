using System.Globalization;
using BlockOps.Core.Events;

namespace BlockOps.Core.Scoring;

/// <summary>
/// The run timer, which the HUD shows. It adds up the frame times, so a pause, which stops the frames, is left out.
/// Each new whole second raises <see cref="GameEvents.RunTimeChanged"/>.
/// </summary>
public sealed class RunTimer
{
    /// <summary>
    /// Time short of a whole second that counts as the whole second. Adding up the frame times leaves rounding errors:
    /// 120 frames of 1/60 second add up to a little less than 2 seconds.
    /// </summary>
    private const double Tolerance = 1e-6;

    private readonly GameEvents _events;

    /// <summary>
    /// Seconds of play so far. A double, as a float would drift by seconds over a long run: 30 minutes of frames add up
    /// to 1802 seconds in floats.
    /// </summary>
    private double _elapsed;

    /// <summary>A timer at 0 that raises its whole seconds on <paramref name="events"/>.</summary>
    public RunTimer(GameEvents events) => _events = events;

    /// <summary>Whole seconds of play so far.</summary>
    public int Seconds { get; private set; }

    /// <summary>
    /// <paramref name="seconds"/> as minutes and seconds, such as 1:05. The minutes go on counting past the hour.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is negative.</exception>
    public static string Format(int seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);

        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
    }

    /// <summary>Counts a frame of <paramref name="delta"/> seconds.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="delta"/> is negative.</exception>
    public void Step(double delta)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(delta);

        _elapsed += delta;
        var seconds = (int)(_elapsed + Tolerance);
        if (seconds == Seconds)
        {
            return;
        }

        Seconds = seconds;
        _events.RaiseRunTimeChanged(seconds);
    }
}
