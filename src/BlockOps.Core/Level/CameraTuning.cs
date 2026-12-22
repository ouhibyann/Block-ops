using BlockOps.Core.Movement;

namespace BlockOps.Core.Level;

/// <summary>Values that set how the camera scrolls the level.</summary>
public static class CameraTuning
{
    /// <summary>
    /// How far across the screen the player goes before he pushes the camera forward, as a fraction of its width from
    /// the left edge: the rest of the screen shows the way ahead.
    /// </summary>
    public const float ScrollLine = 1f / 3;

    /// <summary>
    /// Top scrolling speed, in pixels per second: twice the running speed, so that the camera catches up smoothly with
    /// a player far past the scroll line, as when a lock zone lets it go.
    /// </summary>
    public const float MaxScrollSpeed = 2 * MovementTuning.RunSpeed;

    /// <summary>How long the GO prompt shows, then hides, in turn, in seconds.</summary>
    public const float GoBlinkInterval = 0.25f;

    /// <summary>
    /// How far the screen scrolls on past a cleared lock zone before the GO prompt goes, as a fraction of its width.
    /// </summary>
    public const float GoScrollFraction = 1f / 3;
}
