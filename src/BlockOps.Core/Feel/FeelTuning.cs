namespace BlockOps.Core.Feel;

/// <summary>Values that set how hard the blows of the game look: how it shakes, and how long it stops for them.</summary>
public static class FeelTuning
{
    /// <summary>How far an explosion shakes the view up and down at first, in whole pixels.</summary>
    public const int ShakePixels = 4;

    /// <summary>How long an explosion shakes the view, in seconds.</summary>
    public const float ShakeTime = 0.3f;

    /// <summary>How far a blast of the shotgun shakes the view up and down at first, in whole pixels.</summary>
    public const int JoltPixels = 2;

    /// <summary>How long a blast of the shotgun shakes the view, in seconds.</summary>
    public const float JoltTime = 0.12f;

    /// <summary>How long the shaken view stays up, then down, in turn, in seconds: two frames.</summary>
    public const float ShakeSwing = 2f / 60;

    /// <summary>How long the game stops as the knife kills, in seconds.</summary>
    public const float KnifeKillStop = 0.08f;

    /// <summary>How long the game stops as an explosion kills, in seconds.</summary>
    public const float BlastKillStop = 0.1f;

    /// <summary>How long the game stops as the player dies, in seconds.</summary>
    public const float DeathStop = 0.2f;
}
