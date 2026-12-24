using BlockOps.Core.Weapons;

namespace BlockOps.Core.Level;

/// <summary>
/// Pace of the enemies that a spawner brings in: the first at once, then one per interval, or as soon as none is left
/// alive, so that the fight never pauses. With as many alive as the cap allows, the next waits for room.
/// </summary>
public sealed class Wave
{
    private readonly float _interval;
    private readonly int _maxAlive;
    private float _timeLeft;

    /// <summary>
    /// Wave of <paramref name="count"/> enemies, at most one every <paramref name="interval"/> seconds and
    /// <paramref name="maxAlive"/> alive at once.
    /// </summary>
    public Wave(int count, float interval, int maxAlive)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfNegative(interval);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAlive, 1);
        Left = count;
        _interval = interval;
        _maxAlive = maxAlive;
    }

    /// <summary>Enemies still to come.</summary>
    public int Left { get; private set; }

    /// <summary>
    /// Counts <paramref name="delta"/> seconds, with <paramref name="alive"/> enemies of the wave alive, and returns
    /// whether the next one comes in.
    /// </summary>
    public bool Step(int alive, float delta)
    {
        _timeLeft = Timers.CountDown(_timeLeft, delta);
        if (Left == 0 || alive >= _maxAlive || (alive > 0 && _timeLeft > 0))
        {
            return false;
        }

        Left--;
        _timeLeft = _interval;
        return true;
    }
}
