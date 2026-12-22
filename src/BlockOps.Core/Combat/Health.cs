namespace BlockOps.Core.Combat;

/// <summary>
/// Hit points of something that hits can kill, such as an enemy. It starts full. Once dead, at 0, it ignores hits until
/// it is restored.
/// </summary>
public sealed class Health
{
    /// <summary>Full health of <paramref name="max"/> hit points, at least 1.</summary>
    public Health(int max)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(max, 1);
        Max = max;
        Current = max;
    }

    public int Max { get; }

    public int Current { get; private set; }

    public bool IsDead => Current == 0;

    /// <summary>Takes <paramref name="damage"/> hit points, at least 1, down to 0.</summary>
    public HitOutcome TakeHit(int damage)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(damage, 1);
        if (IsDead)
        {
            return HitOutcome.Ignored;
        }

        Current = Math.Max(Current - damage, 0);
        return IsDead ? HitOutcome.Killed : HitOutcome.Hurt;
    }

    /// <summary>Refills the hit points, which brings the dead back.</summary>
    public void Restore() => Current = Max;
}
