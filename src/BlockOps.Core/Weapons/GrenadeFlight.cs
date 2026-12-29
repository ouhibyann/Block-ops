using System.Numerics;
using BlockOps.Core.Movement;

namespace BlockOps.Core.Weapons;

/// <summary>
/// Flight of a thrown grenade, in pixels and seconds, with y pointing down as in Godot. It leaves the hand along the
/// same arc whatever the aim, falls, and bounces off the scenery, slower at each bounce, until it rests.
/// </summary>
public static class GrenadeFlight
{
    /// <summary>Velocity of a grenade thrown by a player facing <paramref name="facing"/>.</summary>
    public static Vector2 ThrowVelocity(Facing facing)
    {
        var velocity = WeaponTuning.GrenadeThrowVelocity;
        return facing == Facing.Left ? velocity with { X = -velocity.X } : velocity;
    }

    /// <summary>
    /// Velocity that takes a grenade from <paramref name="from"/> to <paramref name="to"/> in <paramref name="time"/>
    /// seconds: the longer, the higher the arc.
    /// </summary>
    public static Vector2 LobVelocity(Vector2 from, Vector2 to, float time) =>
        ((to - from) / time) - new Vector2(0, WeaponTuning.GrenadeGravity * time / 2);

    /// <summary>Velocity after falling for <paramref name="delta"/> seconds.</summary>
    public static Vector2 Fall(Vector2 velocity, float delta) =>
        velocity with { Y = velocity.Y + (WeaponTuning.GrenadeGravity * delta) };

    /// <summary>
    /// Velocity after a bounce off a surface, whose <paramref name="normal"/> is the unit vector pointing out of it. The
    /// speed into the surface comes back out times <see cref="WeaponTuning.GrenadeRestitution"/>, or stops if that is
    /// below <see cref="WeaponTuning.GrenadeRestSpeed"/>, and the speed along it is cut by
    /// <see cref="WeaponTuning.GrenadeFriction"/>. A grenade moving away from the surface doesn't bounce.
    /// </summary>
    public static Vector2 Bounce(Vector2 velocity, Vector2 normal)
    {
        var speedIn = -Vector2.Dot(velocity, normal);
        if (speedIn <= 0)
        {
            return velocity;
        }

        var along = velocity + (normal * speedIn);
        var speedOut = speedIn * WeaponTuning.GrenadeRestitution;
        if (speedOut < WeaponTuning.GrenadeRestSpeed)
        {
            speedOut = 0;
        }

        return (along * WeaponTuning.GrenadeFriction) + (normal * speedOut);
    }

    /// <summary>
    /// Whether a grenade hitting a surface, whose <paramref name="normal"/> is the unit vector pointing out of it, knocks
    /// against it: its speed into the surface is at least <see cref="WeaponTuning.GrenadeKnockSpeed"/>.
    /// </summary>
    public static bool Knocks(Vector2 velocity, Vector2 normal) =>
        -Vector2.Dot(velocity, normal) >= WeaponTuning.GrenadeKnockSpeed;
}
