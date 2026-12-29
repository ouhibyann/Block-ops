namespace BlockOps.Core.Pickups;

/// <summary>Starting values of the pickups and of what the enemies drop, in pixels and seconds.</summary>
public static class PickupTuning
{
    /// <summary>Fewest kills from one drop to the next, the last one included.</summary>
    public const int MinKillsPerDrop = 3;

    /// <summary>Most kills from one drop to the next, the last one included.</summary>
    public const int MaxKillsPerDrop = 6;

    /// <summary>How long a drop stays before it vanishes.</summary>
    public const float DropTime = 10f;

    /// <summary>How long before it vanishes a drop starts to blink.</summary>
    public const float BlinkTime = 3f;

    /// <summary>How long a blinking drop shows, then hides, in turn.</summary>
    public const float BlinkInterval = 0.1f;

    /// <summary>
    /// How long a drop pops out before the player can take it, so that he sees what it is even when he stands on it.
    /// </summary>
    public const float PopTime = 0.25f;

    /// <summary>How fast a drop pops up: it rises about 24 pixels.</summary>
    public const float PopSpeed = 170f;

    public const float Gravity = 600f;

    /// <summary>Share of its speed that a drop bounces back up with.</summary>
    public const float Restitution = 0.35f;

    /// <summary>A drop that would bounce back slower than this lies still instead.</summary>
    public const float RestSpeed = 30f;

    /// <summary>Grenades in an ammo box.</summary>
    public const int AmmoGrenades = 5;

    public const int GoldPoints = 500;

    /// <summary>Points that food gives a player who can't hold any more lives.</summary>
    public const int FoodPoints = 1000;

    /// <summary>How often each kind drops, against the others.</summary>
    public static IReadOnlyList<(PickupKind Kind, int Weight)> DropWeights { get; } =
    [
        (PickupKind.HeavyMachineGun, 10),
        (PickupKind.Shotgun, 10),
        (PickupKind.Flamethrower, 10),
        (PickupKind.RocketLauncher, 10),
        (PickupKind.Ammo, 20),
        (PickupKind.Food, 8),
        (PickupKind.Gold, 32),
    ];
}
