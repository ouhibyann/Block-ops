namespace BlockOps.Core.Pickups;

/// <summary>What the player can pick up.</summary>
public enum PickupKind
{
    /// <summary>The crate marked H, with a heavy machine gun in it.</summary>
    HeavyMachineGun,

    /// <summary>The crate marked S, with a shotgun in it.</summary>
    Shotgun,

    /// <summary>An ammo box: rounds for the gun in hand, and grenades.</summary>
    Ammo,

    /// <summary>Food: a life, or points for a player who can't hold any more.</summary>
    Food,

    /// <summary>Gold: points.</summary>
    Gold,

    /// <summary>The crate marked F, with a flamethrower in it.</summary>
    Flamethrower,

    /// <summary>The crate marked R, with a rocket launcher in it.</summary>
    RocketLauncher,
}
