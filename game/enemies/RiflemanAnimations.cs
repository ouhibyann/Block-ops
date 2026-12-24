using BlockOps.Core.Enemies;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// Names of the Rifleman's animations in his sprite frames: his body shows what he does, by
/// <see cref="RiflemanPhase"/>, and his dead look shows him falling.
/// </summary>
public static class RiflemanAnimations
{
    public static readonly StringName Die = "die";

    private static readonly StringName Idle = "idle";
    private static readonly StringName Walk = "walk";
    private static readonly StringName Run = "run";
    private static readonly StringName Hop = "hop";
    private static readonly StringName Alert = "alert";
    private static readonly StringName Aim = "aim";
    private static readonly StringName Fire = "fire";

    /// <summary>
    /// The body while alive, in <paramref name="phase"/>: walking on patrol or running on the assault while he is
    /// <paramref name="moving"/>, or standing; hopping on the assault while <paramref name="airborne"/>; flinching as he
    /// spots the player, raising his rifle to aim, and firing it.
    /// </summary>
    public static StringName Body(RiflemanPhase phase, bool moving, bool airborne) => phase switch
    {
        RiflemanPhase.Assault when airborne => Hop,
        RiflemanPhase.Assault when moving => Run,
        RiflemanPhase.Alert => Alert,
        RiflemanPhase.Aim => Aim,
        RiflemanPhase.Cooldown => Fire,
        _ => moving ? Walk : Idle,
    };
}
