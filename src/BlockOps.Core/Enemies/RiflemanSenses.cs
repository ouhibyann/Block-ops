namespace BlockOps.Core.Enemies;

/// <summary>What a Rifleman perceives each physics frame: see <see cref="RiflemanBrain.Step"/>.</summary>
public readonly record struct RiflemanSenses
{
    /// <summary>Where the Rifleman stands, along x.</summary>
    public float X { get; init; }

    /// <summary>Where the player stands, along x, while he is alive. Null without a living player.</summary>
    public float? PlayerX { get; init; }

    /// <summary>The Rifleman is on the screen. Off it, it holds its fire, and waits unless it is on the assault.</summary>
    public bool OnScreen { get; init; }

    /// <summary>The Rifleman stands on the ground, rather than fall or hop.</summary>
    public bool OnFloor { get; init; }

    /// <summary>A wall stopped the Rifleman's last move forward.</summary>
    public bool Blocked { get; init; }

    /// <summary>Another enemy already stands here, level with the Rifleman or at its heels.</summary>
    public bool Crowded { get; init; }

    /// <summary>One more step forward, and the Rifleman falls into a pit.</summary>
    public bool PitAhead { get; init; }
}
