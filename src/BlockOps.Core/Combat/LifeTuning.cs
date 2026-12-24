namespace BlockOps.Core.Combat;

/// <summary>Starting values of the player's lives, in seconds.</summary>
public static class LifeTuning
{
    /// <summary>Lives at the start, counting the one being played.</summary>
    public const int LivesAtStart = 3;

    /// <summary>Most lives that food brings the player to.</summary>
    public const int MaxLives = 9;

    /// <summary>How long the player lies dead before respawning, or before the game is over.</summary>
    public const float DeathTime = 1f;

    /// <summary>How long a respawned player stays invulnerable, blinking.</summary>
    public const float InvulnerableTime = 2f;

    /// <summary>How long the blinking body shows, then hides, in turn.</summary>
    public const float BlinkInterval = 0.1f;

    /// <summary>Continues at the start: how many times the player can go on once the game is over.</summary>
    public const int ContinuesAtStart = 3;

    /// <summary>How long the player has to take a continue, counted down in whole seconds.</summary>
    public const float ContinueTime = 10f;

    /// <summary>
    /// How long after the game is over the player's answer starts to count: he may still be mashing the buttons.
    /// </summary>
    public const float AnswerDelay = 0.5f;
}
