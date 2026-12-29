using System.Numerics;

namespace BlockOps.Core.Weapons;

/// <summary>Guidance of the player's rockets. A rocket cannot turn on the spot or chase someone behind it.</summary>
public static class RocketFlight
{
    public static Vector2? NearestAhead(Vector2 position, Vector2 direction, IEnumerable<Vector2> targets)
    {
        Vector2? nearest = null;
        var best = float.PositiveInfinity;
        foreach (var target in targets)
        {
            var offset = target - position;
            var distance = offset.LengthSquared();
            if (Vector2.Dot(offset, direction) > 0 && distance < best)
            {
                nearest = target;
                best = distance;
            }
        }

        return nearest;
    }

    /// <summary>Turns a unit heading towards the target at the rocket's turn rate, without overshooting.</summary>
    public static Vector2 Steer(Vector2 position, Vector2 direction, Vector2? target, float delta)
    {
        if (target is not { } point)
        {
            return direction;
        }

        var offset = point - position;
        var cross = (direction.X * offset.Y) - (direction.Y * offset.X);
        var angle = MathF.Atan2(cross, Vector2.Dot(direction, offset));
        var limit = WeaponTuning.RocketTurnRate * delta;
        var turn = Math.Clamp(angle, -limit, limit);
        return Vector2.Normalize(Vector2.Transform(direction, Matrix3x2.CreateRotation(turn)));
    }
}
