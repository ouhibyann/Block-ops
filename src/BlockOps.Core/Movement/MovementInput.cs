namespace BlockOps.Core.Movement;

/// <summary>The controls, read once per physics frame.</summary>
public readonly record struct MovementInput
{
    /// <summary>
    /// Horizontal input, from -1 (left) to 1 (right). Only its sign counts: a stick tilted past its dead zone runs at
    /// full speed.
    /// </summary>
    public float MoveX { get; init; }

    /// <summary>Down is held: crouch on the floor, or drop through a one-way platform with jump.</summary>
    public bool Down { get; init; }

    /// <summary>Jump was pressed since the last frame.</summary>
    public bool JumpPressed { get; init; }

    /// <summary>Jump is held. Releasing it during the climb cuts the jump short.</summary>
    public bool JumpHeld { get; init; }
}
