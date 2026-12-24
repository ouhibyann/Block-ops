using BlockOps.Core.Weapons;

namespace BlockOps.Core.Enemies;

/// <summary>Starting values of the Rifleman, in pixels and seconds.</summary>
public static class RiflemanTuning
{
    /// <summary>Hit points: any hit kills it, as it does every standard enemy.</summary>
    public const int MaxHealth = 1;

    /// <summary>Points that killing it scores.</summary>
    public const int Points = 100;

    /// <summary>Walking speed on patrol: a slow walk, under a quarter of the player's running speed.</summary>
    public const float PatrolSpeed = 20f;

    /// <summary>How far it spots the player, ahead or behind: half the 384-pixel screen.</summary>
    public const float SightRange = 192f;

    /// <summary>How long it shows the alert once it spots the player, before it aims.</summary>
    public const float AlertTime = 0.5f;

    /// <summary>How long it aims, rifle raised, before each shot: the tell that a shot is coming.</summary>
    public const float AimTime = 0.4f;

    /// <summary>How long it holds its rifle down after a shot, before it aims again.</summary>
    public const float CooldownTime = 1.2f;

    /// <summary>
    /// The rifle. It fires a shot every 1.6 s at most, aim included, and its slow bullets, 2 pixels a frame, take
    /// 3.2 s to cross the screen: there's time to crouch under them or jump over them.
    /// </summary>
    public static readonly WeaponStats Rifle = new()
    {
        FireInterval = AimTime + CooldownTime,
        MaxShotsOnScreen = 2,
        ShotSpeed = 120f,
        Damage = 1,
    };
}
