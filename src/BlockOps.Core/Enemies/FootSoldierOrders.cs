using BlockOps.Core.Movement;

namespace BlockOps.Core.Enemies;

/// <summary>
/// What an enemy on foot does during a physics frame: see <see cref="FootSoldierBrain.Step"/>. The default stands still.
/// </summary>
public readonly record struct FootSoldierOrders
{
    /// <summary>Speed along x, in pixels per second: negative to the left, 0 to stand.</summary>
    public float VelocityX { get; init; }

    /// <summary>It hops, at <see cref="FootSoldierTuning.HopSpeed"/>.</summary>
    public bool Hops { get; init; }

    /// <summary>It drops through the platform that it stands on, for <see cref="MovementTuning.DropThroughTime"/>.</summary>
    public bool Drops { get; init; }

    /// <summary>It attacks straight ahead: it fires its gun, or strikes with its blade.</summary>
    public bool Attacks { get; init; }

    /// <summary>It spots the player during this frame, on patrol, and shows the alert.</summary>
    public bool Spots { get; init; }
}
