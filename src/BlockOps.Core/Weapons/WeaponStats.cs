namespace BlockOps.Core.Weapons;

/// <summary>How a weapon fires, in pixels and seconds.</summary>
public readonly record struct WeaponStats
{
    /// <summary>Shortest time between two shots.</summary>
    public float FireInterval { get; init; }

    /// <summary>Most shots in flight at once: the next shot waits for one to hit or leave the screen.</summary>
    public int MaxShotsOnScreen { get; init; }

    /// <summary>Speed of a shot, in pixels per second.</summary>
    public float ShotSpeed { get; init; }

    /// <summary>
    /// How far the blast of a shotgun reaches from the middle of the gun, in pixels: it fires no bullet, but hits
    /// everyone within its <see cref="Spread"/> at once. At 0, the gun fires bullets.
    /// </summary>
    public float BlastReach { get; init; }

    /// <summary>Hit points that a shot takes.</summary>
    public int Damage { get; init; }

    /// <summary>Whether it keeps firing while shoot is held, rather than once a press.</summary>
    public bool Automatic { get; init; }

    /// <summary>A stream cuts off on release, even if a press would normally be buffered.</summary>
    public bool Continuous { get; init; }

    /// <summary>How far a shot strays from the aim at most, in degrees to either side.</summary>
    public float Spread { get; init; }

    /// <summary>
    /// Time that the gun takes to turn a quarter while it fires, so that its shots sweep the angles in between: see
    /// <see cref="Aiming.Sweep"/>. At 0, it turns at once.
    /// </summary>
    public float SweepTime { get; init; }

    /// <summary>Rounds in a crate of the weapon.</summary>
    public int CrateRounds { get; init; }

    /// <summary>Most rounds that the player holds, or null for a weapon that never runs out.</summary>
    public int? MaxRounds { get; init; }
}
