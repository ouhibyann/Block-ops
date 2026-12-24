using BlockOps.Core.Events;

namespace BlockOps.Core.Weapons;

/// <summary>
/// The player's hand grenades. The supply starts with <see cref="WeaponTuning.GrenadesAtStart"/>, and holds up to
/// <see cref="WeaponTuning.MaxGrenades"/>. Each change of the count raises <see cref="GameEvents.GrenadesChanged"/>.
/// </summary>
public sealed class GrenadeSupply
{
    private readonly GameEvents _events;

    public GrenadeSupply(GameEvents events)
    {
        _events = events;
        Count = WeaponTuning.GrenadesAtStart;
    }

    /// <summary>Number of grenades left.</summary>
    public int Count { get; private set; }

    /// <summary>Takes a grenade to throw.</summary>
    /// <exception cref="InvalidOperationException">No grenade is left.</exception>
    public void Take()
    {
        if (Count == 0)
        {
            throw new InvalidOperationException("No grenade is left to take.");
        }

        SetCount(Count - 1);
    }

    /// <summary>
    /// Adds <paramref name="amount"/> grenades, at least 1, up to the maximum: an ammo box adds 5.
    /// </summary>
    public void Add(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(amount, 1);
        SetCount(Math.Min(Count + amount, WeaponTuning.MaxGrenades));
    }

    /// <summary>
    /// Tops the supply up to <see cref="WeaponTuning.GrenadesAtStart"/>, as a respawn does: any grenades above are
    /// kept.
    /// </summary>
    public void Refill() => SetCount(Math.Max(Count, WeaponTuning.GrenadesAtStart));

    /// <summary>
    /// Sets the number of grenades to <paramref name="count"/>, from 0 to <see cref="WeaponTuning.MaxGrenades"/>, as the
    /// debug console does. A change raises <see cref="GameEvents.GrenadesChanged"/>.
    /// </summary>
    public void SetCount(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, WeaponTuning.MaxGrenades);
        if (count == Count)
        {
            return;
        }

        Count = count;
        _events.RaiseGrenadesChanged(count);
    }
}
