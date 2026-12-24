namespace BlockOps.Core.Movement;

/// <summary>
/// Starting values of the player movement, in pixels and seconds, with y pointing down as in Godot. A jump is set by
/// its height and its time to the apex, which give the gravity and the take-off speed.
/// </summary>
public static class MovementTuning
{
    /// <summary>Running speed: about 4 s to cross the 384-pixel screen.</summary>
    public const float RunSpeed = 90f;

    /// <summary>Crawling speed, while crouched.</summary>
    public const float CrawlSpeed = 45f;

    /// <summary>Height of a jump with the button held: 3.5 tiles.</summary>
    public const float JumpHeight = 56f;

    /// <summary>Height of a tapped jump.</summary>
    public const float MinJumpHeight = 16f;

    /// <summary>Time from the take-off to the apex of a held jump: short, for a snappy arcade jump.</summary>
    public const float JumpTimeToApex = 0.32f;

    public const float Gravity = 2 * JumpHeight / (JumpTimeToApex * JumpTimeToApex);

    /// <summary>Upward speed at take-off.</summary>
    public const float JumpSpeed = 2 * JumpHeight / JumpTimeToApex;

    /// <summary>Releasing the button cuts a faster climb to this speed, which rises <see cref="MinJumpHeight"/> more.</summary>
    public static readonly float MinJumpSpeed = MathF.Sqrt(2 * Gravity * MinJumpHeight);

    public const float MaxFallSpeed = 400f;

    /// <summary>How long after walking off a ledge a jump still takes off.</summary>
    public const float CoyoteTime = 0.1f;

    /// <summary>How long before landing a jump press still counts: the jump takes off on landing.</summary>
    public const float JumpBufferTime = 0.1f;

    /// <summary>
    /// How long the player ignores one-way platforms after down + jump. The player falls about 24 pixels meanwhile, so
    /// a platform closer than that below is skipped too.
    /// </summary>
    public const float DropThroughTime = 0.2f;
}
