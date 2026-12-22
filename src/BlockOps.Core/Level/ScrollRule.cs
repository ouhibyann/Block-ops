namespace BlockOps.Core.Level;

/// <summary>How the camera scrolls the level: forward only, as the player pushes it.</summary>
public static class ScrollRule
{
    /// <summary>
    /// Left edge of the screen after a frame of <paramref name="delta"/> seconds, from <paramref name="left"/>, with the
    /// player at <paramref name="playerX"/> on a screen <paramref name="screenWidth"/> wide. Past the scroll line, the
    /// player pushes the screen forward, at <see cref="CameraTuning.MaxScrollSpeed"/> at most, as far as
    /// <paramref name="stop"/>, where a lock zone or the level end holds it. It never scrolls back.
    /// </summary>
    public static float Follow(float left, float playerX, float screenWidth, float stop, float delta)
    {
        var target = Math.Min(playerX - (screenWidth * CameraTuning.ScrollLine), stop);
        return target <= left ? left : Math.Min(target, left + (CameraTuning.MaxScrollSpeed * delta));
    }
}
