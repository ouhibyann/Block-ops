using BlockOps.Core.Animation;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Names of the trooper's animations in his sprite frames: his legs show a <see cref="LegsPose"/>, his torso an
/// <see cref="ArmsAction"/>, standing or crouched, and his dead look shows him falling.
/// </summary>
public static class TrooperAnimations
{
    public static readonly StringName Die = "die";

    private static readonly StringName LegsIdle = "legs_idle";
    private static readonly StringName LegsRun = "legs_run";
    private static readonly StringName LegsJump = "legs_jump";
    private static readonly StringName LegsFall = "legs_fall";
    private static readonly StringName LegsCrouch = "legs_crouch";
    private static readonly StringName LegsCrawl = "legs_crawl";
    private static readonly StringName AimForward = "torso_aim_forward";
    private static readonly StringName AimUp = "torso_aim_up";
    private static readonly StringName AimDown = "torso_aim_down";
    private static readonly StringName ShootForward = "torso_shoot_forward";
    private static readonly StringName ShootUp = "torso_shoot_up";
    private static readonly StringName ShootDown = "torso_shoot_down";
    private static readonly StringName Slash = "torso_slash";
    private static readonly StringName Throw = "torso_throw";
    private static readonly StringName CrouchAim = "torso_crouch_aim";
    private static readonly StringName CrouchShoot = "torso_crouch_shoot";
    private static readonly StringName CrouchSlash = "torso_crouch_slash";
    private static readonly StringName CrouchThrow = "torso_crouch_throw";

    public static StringName Legs(LegsPose pose) => pose switch
    {
        LegsPose.Run => LegsRun,
        LegsPose.Jump => LegsJump,
        LegsPose.Fall => LegsFall,
        LegsPose.Crouch => LegsCrouch,
        LegsPose.Crawl => LegsCrawl,
        _ => LegsIdle,
    };

    /// <summary>
    /// The torso doing <paramref name="action"/>, or else holding the pistol out. Standing, it aims and shoots along
    /// <paramref name="aim"/>; crouched, forward only.
    /// </summary>
    public static StringName Torso(ArmsAction action, Aim aim, bool crouching) => action switch
    {
        ArmsAction.Shoot when crouching => CrouchShoot,
        ArmsAction.Shoot => aim switch { Aim.Up => ShootUp, Aim.Down => ShootDown, _ => ShootForward },
        ArmsAction.Slash => crouching ? CrouchSlash : Slash,
        ArmsAction.Throw => crouching ? CrouchThrow : Throw,
        _ when crouching => CrouchAim,
        _ => aim switch { Aim.Up => AimUp, Aim.Down => AimDown, _ => AimForward },
    };
}
