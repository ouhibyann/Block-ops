using System.Numerics;

namespace BlockOps.Core.Movement;

/// <summary>Result of <see cref="PlayerMovement.Step"/>: the next state, and the velocity to move the body with.</summary>
public readonly record struct MovementStep(MovementState State, Vector2 Velocity)
{
    /// <summary>The body takes off for a jump during this frame.</summary>
    public bool Jumps { get; init; }
}
