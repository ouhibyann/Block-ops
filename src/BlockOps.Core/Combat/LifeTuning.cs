namespace BlockOps.Core.Combat;

/// <summary>Starting values of the player's lives, in seconds.</summary>
public static class LifeTuning
{
    /// <summary>Lives at the start, counting the one being played.</summary>
    public const int LivesAtStart = 3;

    /// <summary>How long the player lies dead before respawning, or before the game is over.</summary>
    public const float DeathTime = 1f;

    /// <summary>How long a respawned player stays invulnerable, blinking.</summary>
    public const float InvulnerableTime = 2f;

    /// <summary>How long the blinking body shows, then hides, in turn.</summary>
    public const float BlinkInterval = 0.1f;
}
