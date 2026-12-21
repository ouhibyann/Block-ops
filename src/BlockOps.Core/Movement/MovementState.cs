namespace BlockOps.Core.Movement;

/// <summary>
/// Movement state carried from one physics frame to the next. The default value is a player standing and facing right,
/// with no timer running.
/// </summary>
public readonly record struct MovementState
{
    public Facing Facing { get; init; }

    public bool IsCrouching { get; init; }

    /// <summary>The body climbs from a jump, which releasing the button cuts short.</summary>
    public bool IsRising { get; init; }

    /// <summary>Horizontal speed kept in the air: the speed at take-off, from a jump or a walk off a ledge.</summary>
    public float AirSpeedX { get; init; }

    /// <summary>Time left to jump after leaving the floor.</summary>
    public float CoyoteTimeLeft { get; init; }

    /// <summary>Time left for an early jump press to take off on landing.</summary>
    public float JumpBufferLeft { get; init; }

    /// <summary>Time left ignoring one-way platforms, after a drop.</summary>
    public float DropThroughTimeLeft { get; init; }

    public bool IsDroppingThrough => DropThroughTimeLeft > 0;
}
