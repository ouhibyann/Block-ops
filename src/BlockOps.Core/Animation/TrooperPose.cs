using System.Numerics;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Animation;

/// <summary>
/// Rules of what the trooper shows: his legs from his movement and, over them, his arms, which hold the gun along the
/// aim or show an action for a moment. The art draws the actions to last as long as they show.
/// </summary>
public static class TrooperPose
{
    /// <summary>How long a shot shows, in seconds: the gun recoils.</summary>
    public const float ShootShowTime = 0.1f;

    /// <summary>How long a blast of the shotgun shows, in seconds: it recoils, then he pumps it.</summary>
    public const float PumpShowTime = 0.4f;

    /// <summary>
    /// Degrees between two of the angles that the heavy gun is drawn at, from straight down to straight up, as it sweeps.
    /// </summary>
    public const int GunAngleStep = 30;

    /// <summary>From where the heavy gun, or the shotgun, turns to its muzzle, in pixels.</summary>
    public const float HeavyGunReach = 15;

    /// <summary>How long a slash shows, in seconds.</summary>
    public const float SlashShowTime = 0.15f;

    /// <summary>How long a throw shows, in seconds.</summary>
    public const float ThrowShowTime = 0.2f;

    /// <summary>
    /// Offset of the torso over the legs, in rows down, at each frame of the legs running: a row up as a foot pushes
    /// off, level as one lands.
    /// </summary>
    public static IReadOnlyList<int> RunBob { get; } = [0, -1, -1, 0, -1, -1];

    /// <summary>
    /// Offset of the torso over the legs, in rows down, at frame <paramref name="frame"/> of what they show: by the
    /// <see cref="RunBob"/> while they run, none otherwise.
    /// </summary>
    public static int TorsoOffset(LegsPose legs, int frame) => legs == LegsPose.Run ? RunBob[frame] : 0;

    /// <summary>
    /// What the legs show. <paramref name="velocity"/> is the one the movement asks for, in pixels per second with y
    /// pointing down, before walls stop the body: pushing against a wall or the edge of the screen, he runs on the spot.
    /// </summary>
    public static LegsPose Legs(bool crouching, bool onFloor, Vector2 velocity) =>
        crouching ? (onFloor && velocity.X != 0 ? LegsPose.Crawl : LegsPose.Crouch)
        : !onFloor ? (velocity.Y < 0 ? LegsPose.Jump : LegsPose.Fall)
        : velocity.X != 0 ? LegsPose.Run
        : LegsPose.Idle;

    /// <summary>
    /// What the arms show after a physics frame of <paramref name="delta"/> seconds, with the
    /// <paramref name="attack"/> of the trigger and the grenade the player <paramref name="throws"/> during it, if any,
    /// the <paramref name="weapon"/> in hand. An action shows for its time, unless another starts: a throw first, then a
    /// slash, then a shot.
    /// </summary>
    public static ArmsStep Arms(ArmsState state, WeaponKind weapon, Attack? attack, bool throws, float delta)
    {
        var (action, showTime) = throws ? (ArmsAction.Throw, ThrowShowTime)
            : attack == Attack.Knife ? (ArmsAction.Slash, SlashShowTime)
            : attack == Attack.Shot ? (ArmsAction.Shoot, weapon == WeaponKind.Shotgun ? PumpShowTime : ShootShowTime)
            : (ArmsAction.None, 0f);
        if (action != ArmsAction.None)
        {
            return new ArmsStep(new ArmsState { Action = action, TimeLeft = showTime }, Starts: true);
        }

        var timeLeft = Timers.CountDown(state.TimeLeft, delta);
        return new ArmsStep(timeLeft > 0 ? state with { TimeLeft = timeLeft } : default, Starts: false);
    }
}
