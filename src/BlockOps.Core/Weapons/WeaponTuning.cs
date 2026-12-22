namespace BlockOps.Core.Weapons;

/// <summary>Starting values of the weapons, in pixels and seconds.</summary>
public static class WeaponTuning
{
    /// <summary>
    /// The default weapon, with unlimited ammo. It fires as fast as the player taps, up to 10 shots per second, and its
    /// bullets cross the 384-pixel screen in about 1 s.
    /// </summary>
    public static readonly WeaponStats Pistol = new()
    {
        FireInterval = 0.1f,
        MaxShotsOnScreen = 6,
        ShotSpeed = 400f,
        Damage = 1,
    };

    /// <summary>How long a press made before the weapon is ready still fires, as soon as it is.</summary>
    public const float ShotBufferTime = 0.1f;
}
