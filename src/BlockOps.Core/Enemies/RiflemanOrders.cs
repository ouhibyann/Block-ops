namespace BlockOps.Core.Enemies;

/// <summary>
/// What a Rifleman does during a physics frame: see <see cref="RiflemanBrain.Step"/>. The default stands still.
/// </summary>
public readonly record struct RiflemanOrders
{
    /// <summary>Walking speed, in pixels per second: negative to the left, 0 to stand.</summary>
    public float VelocityX { get; init; }

    /// <summary>It hops, at <see cref="RiflemanTuning.HopSpeed"/>, over what blocks its way.</summary>
    public bool Hops { get; init; }

    /// <summary>It fires a shot straight ahead, from its rifle.</summary>
    public bool Fires { get; init; }

    /// <summary>It spots the player during this frame, on patrol, and shows the alert.</summary>
    public bool Spots { get; init; }
}
