using System.Numerics;
using BlockOps.Core.Movement;

namespace BlockOps.Core.Weapons;

/// <summary>Rules of the player's aim: forward, up, down while airborne, and the crouched shot.</summary>
public static class Aiming
{
    /// <summary>
    /// Decides the aim from the vertical input, from -1 (up) to 1 (down), and the state of the body after its move. Up
    /// and down held together cancel out, and a crouched player shoots forward, from the low gun.
    /// </summary>
    public static Aim Resolve(float vertical, bool onFloor, bool crouching) =>
        crouching ? Aim.Forward
        : vertical < 0 ? Aim.Up
        : vertical > 0 && !onFloor ? Aim.Down
        : Aim.Forward;

    /// <summary>Unit vector of a shot, with y pointing down as in Godot.</summary>
    public static Vector2 Direction(Aim aim, Facing facing) => aim switch
    {
        Aim.Up => -Vector2.UnitY,
        Aim.Down => Vector2.UnitY,
        _ => facing == Facing.Left ? -Vector2.UnitX : Vector2.UnitX,
    };
}
