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
    private static readonly StringName Alert = "alert";
    private static readonly StringName Aim = "aim";
    private static readonly StringName Fire = "fire";

    /// <summary>
    /// The body while alive, in <paramref name="phase"/>: on patrol, walking or standing; then flinching as he spots the
    /// player, raising his rifle to aim, and firing it.
    /// </summary>
    public static StringName Body(RiflemanPhase phase, bool walking) => phase switch
    {
        RiflemanPhase.Alert => Alert,
        RiflemanPhase.Aim => Aim,
        RiflemanPhase.Cooldown => Fire,
        _ => walking ? Walk : Idle,
    };
}
