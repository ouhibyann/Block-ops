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

    /// <summary>How long a press made before the trigger is ready still attacks, as soon as it is.</summary>
    public const float ShotBufferTime = 0.1f;

    /// <summary>How far the knife reaches past the front of the body: see <see cref="Knife"/>.</summary>
    public const float KnifeReach = 6f;

    /// <summary>Shortest time from a slash to the next attack, slash or shot: at most 4 slashes a second.</summary>
    public const float KnifeSlashInterval = 0.25f;

    /// <summary>Hit points that a slash takes: it kills a standard enemy, which has 1.</summary>
    public const int KnifeDamage = 1;
}
