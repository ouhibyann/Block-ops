using System.Numerics;

namespace BlockOps.Core.Enemies;

/// <summary>
/// What an enemy on foot perceives each physics frame, in pixels with y pointing down as in Godot: see
/// <see cref="FootSoldierBrain.Step"/>.
/// </summary>
public readonly record struct FootSoldierSenses
{
    /// <summary>Where its feet are.</summary>
    public Vector2 Feet { get; init; }

    /// <summary>Where the player's feet are, while he is alive. Null without a living player.</summary>
    public Vector2? Player { get; init; }

    /// <summary>The player stands on something, rather than fall or jump.</summary>
    public bool PlayerOnFloor { get; init; }

    /// <summary>It is on the screen. Off it, it holds its attacks, and waits unless it is on the assault.</summary>
    public bool OnScreen { get; init; }

    /// <summary>It stands on the ground, rather than fall or hop.</summary>
    public bool OnFloor { get; init; }

    /// <summary>A wall stopped its last move forward.</summary>
    public bool Blocked { get; init; }

    /// <summary>A wall stands between it and the player, where its shots would hit it.</summary>
    public bool Covered { get; init; }

    /// <summary>Another enemy already stands here, level with it or at its heels.</summary>
    public bool Crowded { get; init; }

    /// <summary>One more step forward, and it falls into a pit.</summary>
    public bool PitAhead { get; init; }
}
