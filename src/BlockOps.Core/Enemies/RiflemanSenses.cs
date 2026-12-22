namespace BlockOps.Core.Enemies;

/// <summary>What a Rifleman perceives each physics frame: see <see cref="RiflemanBrain.Step"/>.</summary>
public readonly record struct RiflemanSenses
{
    /// <summary>Where the Rifleman stands, along x.</summary>
    public float X { get; init; }

    /// <summary>Where the player stands, along x, while he is alive. Null without a living player.</summary>
    public float? PlayerX { get; init; }

    /// <summary>The Rifleman is on the screen. Off it, the Rifleman waits.</summary>
    public bool OnScreen { get; init; }

    /// <summary>A wall stopped the Rifleman's last move forward.</summary>
    public bool Blocked { get; init; }
}
