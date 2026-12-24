using BlockOps.Core.Movement;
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

    /// <summary>How long it holds its rifle down after a shot, before it goes on with its assault.</summary>
    public const float CooldownTime = 0.3f;

    /// <summary>How long it runs at the player, at least, before it stops to aim again.</summary>
    public const float AssaultTime = 0.9f;

    /// <summary>Running speed on the assault: the player still outruns it.</summary>
    public const float AssaultSpeed = 70f;

    /// <summary>
    /// How near it first comes to the player, at the nearest. Each one draws its own distance, up to
    /// <see cref="MaxFirstStandOff"/>, so that they spread out.
    /// </summary>
    public const int MinFirstStandOff = 64;

    /// <summary>How near it first comes to the player, at the farthest.</summary>
    public const int MaxFirstStandOff = 144;

    /// <summary>How much nearer it comes after each shot.</summary>
    public const float PressOn = 24f;

    /// <summary>How near it ends up: just out of reach of the player's knife.</summary>
    public const float MinStandOff = 32f;

    /// <summary>Height of its hop: over a crate, two tiles high.</summary>
    public const float HopHeight = 44f;

    /// <summary>Upward speed of its hop, under the gravity of the player's jumps.</summary>
    public static readonly float HopSpeed = MathF.Sqrt(2 * MovementTuning.Gravity * HopHeight);

    /// <summary>
    /// The rifle. It fires a shot every 1.6 s at most, aim included, and its slow bullets, 2 pixels a frame, take
    /// 3.2 s to cross the screen: there's time to crouch under them or jump over them.
    /// </summary>
    public static readonly WeaponStats Rifle = new()
    {
        FireInterval = AimTime + CooldownTime + AssaultTime,
        MaxShotsOnScreen = 2,
        ShotSpeed = 120f,
        Damage = 1,
    };
}
