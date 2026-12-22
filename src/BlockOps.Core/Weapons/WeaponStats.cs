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

    /// <summary>Hit points that a shot takes.</summary>
    public int Damage { get; init; }
}
