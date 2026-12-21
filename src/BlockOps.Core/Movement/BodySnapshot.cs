using System.Numerics;

namespace BlockOps.Core.Movement;

/// <summary>What the physics engine reports about the player's body after its last move.</summary>
public readonly record struct BodySnapshot
{
    /// <summary>
    /// Velocity after the last move, in pixels per second with y pointing down. A collision removes the part of the
    /// velocity it blocked: standing on the floor leaves no vertical speed.
    /// </summary>
    public Vector2 Velocity { get; init; }

    public bool OnFloor { get; init; }

    /// <summary>The floor under the body is a one-way platform, which down + jump drops through.</summary>
    public bool OnOneWayPlatform { get; init; }

    /// <summary>A ceiling leaves no room to stand up. Only checked while crouched.</summary>
    public bool UnderLowCeiling { get; init; }
}
