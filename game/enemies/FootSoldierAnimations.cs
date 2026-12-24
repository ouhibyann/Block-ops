using BlockOps.Core.Enemies;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Names of the animations that every enemy on foot has in its sprite frames: its body shows what it does, by
/// <see cref="FootSoldierPhase"/>, and its dead look shows it falling.
/// </summary>
public static class FootSoldierAnimations
{
    public static readonly StringName Die = "die";

    private static readonly StringName Idle = "idle";
    private static readonly StringName Walk = "walk";
    private static readonly StringName Run = "run";
    private static readonly StringName Hop = "hop";
    private static readonly StringName Hang = "hang";
    private static readonly StringName Alert = "alert";
    private static readonly StringName Aim = "aim";
    private static readonly StringName Fire = "fire";

    /// <summary>
    /// The body while alive, in <paramref name="phase"/>: walking on patrol or running on the assault while it is
    /// <paramref name="moving"/>, or standing; hopping on the assault while <paramref name="airborne"/>; hanging under its
    /// parachute; flinching as it spots the player, raising its weapon to aim, and attacking.
    /// </summary>
    public static StringName Body(FootSoldierPhase phase, bool moving, bool airborne) => phase switch
    {
        FootSoldierPhase.Assault when airborne => Hop,
        FootSoldierPhase.Assault when moving => Run,
        FootSoldierPhase.Descent => Hang,
        FootSoldierPhase.Alert => Alert,
        FootSoldierPhase.Aim => Aim,
        FootSoldierPhase.Cooldown => Fire,
        _ => moving ? Walk : Idle,
    };
}
