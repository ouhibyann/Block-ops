namespace BlockOps.Core.Weapons;

/// <summary>The guns that the player can hold: see <see cref="HeldWeapon"/>.</summary>
public enum WeaponKind
{
    /// <summary>The default gun, which never runs out.</summary>
    Pistol,

    /// <summary>The heavy machine gun, from the crates marked H.</summary>
    HeavyMachineGun,

    /// <summary>The shotgun, from the crates marked S.</summary>
    Shotgun,

    /// <summary>The flamethrower, from the crates marked F.</summary>
    Flamethrower,

    /// <summary>The rocket launcher, from the crates marked R.</summary>
    RocketLauncher,
}
