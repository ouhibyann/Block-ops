using BlockOps.Core.Events;

namespace BlockOps.Core.Weapons;

/// <summary>
/// The gun in the player's hands, and its rounds. He starts with the pistol, which never runs out, and is back to it as
/// soon as he fires the last round of another. A change of gun raises <see cref="GameEvents.WeaponChanged"/>, and one
/// of its rounds <see cref="GameEvents.AmmoChanged"/>.
/// </summary>
public sealed class HeldWeapon(GameEvents events)
{
    public WeaponKind Kind { get; private set; }

    /// <summary>Rounds left, or null for a weapon that never runs out.</summary>
    public int? Rounds { get; private set; }

    /// <summary>How the weapon fires.</summary>
    public WeaponStats Stats => WeaponTuning.StatsOf(Kind);

    /// <summary>
    /// Takes the weapon of <paramref name="kind"/> out of its crate. The one already held gets the rounds of the crate
    /// on top of its own, up to its maximum; any other is dropped.
    /// </summary>
    public void PickUp(WeaponKind kind)
    {
        var stats = WeaponTuning.StatsOf(kind);
        var kept = kind == Kind ? Rounds ?? 0 : 0;
        Hold(kind, stats.MaxRounds is { } max ? Math.Min(kept + stats.CrateRounds, max) : null);
    }

    /// <summary>Uses up the round of a shot: with none left, the pistol is back in hand.</summary>
    public void UseRound()
    {
        if (Rounds is not { } rounds)
        {
            return;
        }

        if (rounds > 1)
        {
            Hold(Kind, rounds - 1);
        }
        else
        {
            Drop();
        }
    }

    /// <summary>
    /// Adds a crate's worth of rounds to the weapon in hand, up to its maximum, as an ammo box does. The pistol needs
    /// none.
    /// </summary>
    public void Reload() => PickUp(Kind);

    /// <summary>Fills the weapon up to its maximum.</summary>
    public void Fill() => Hold(Kind, Stats.MaxRounds);

    /// <summary>Goes back to the pistol, as a death does.</summary>
    public void Drop() => Hold(WeaponKind.Pistol, null);

    private void Hold(WeaponKind kind, int? rounds)
    {
        var (kindBefore, roundsBefore) = (Kind, Rounds);
        (Kind, Rounds) = (kind, rounds);
        if (kind != kindBefore)
        {
            events.RaiseWeaponChanged(kind);
        }

        if (rounds != roundsBefore)
        {
            events.RaiseAmmoChanged(rounds);
        }
    }
}
