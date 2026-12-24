using System.Numerics;
using BlockOps.Core.Movement;

namespace BlockOps.Core.Weapons;

/// <summary>Rules of the player's aim: forward, up, down while airborne, and the crouched shot.</summary>
public static class Aiming
{
    private const float QuarterTurn = 90;

    /// <summary>
    /// Decides the aim from the vertical input, from -1 (up) to 1 (down), and the state of the body after its move. Up
    /// and down held together cancel out, and a crouched player shoots forward, from the low gun.
    /// </summary>
    public static Aim Resolve(float vertical, bool onFloor, bool crouching) =>
        crouching ? Aim.Forward
        : vertical < 0 ? Aim.Up
        : vertical > 0 && !onFloor ? Aim.Down
        : Aim.Forward;

    /// <summary>The angle of a gun held along <paramref name="aim"/>, in degrees up from forward.</summary>
    public static float Angle(Aim aim) => aim switch
    {
        Aim.Up => QuarterTurn,
        Aim.Down => -QuarterTurn,
        _ => 0,
    };

    /// <summary>
    /// The angle of a gun held at <paramref name="angle"/>, in degrees up from forward, after <paramref name="delta"/>
    /// more seconds of turning to <paramref name="aim"/>, by a quarter turn every <paramref name="sweepTime"/>: the shots
    /// it fires meanwhile sweep the angles in between.
    /// </summary>
    public static float Sweep(float angle, Aim aim, float sweepTime, float delta)
    {
        var left = Angle(aim) - angle;
        var turn = QuarterTurn / sweepTime * delta;
        return MathF.Abs(left) <= turn ? Angle(aim) : angle + MathF.CopySign(turn, left);
    }

    /// <summary>
    /// Unit vector of a shot fired <paramref name="angle"/> degrees up from forward, with y pointing down as in Godot.
    /// </summary>
    public static Vector2 Direction(float angle, Facing facing)
    {
        var (sin, cos) = MathF.SinCos(float.DegreesToRadians(angle));
        return new Vector2(facing == Facing.Left ? -cos : cos, -sin);
    }
}
