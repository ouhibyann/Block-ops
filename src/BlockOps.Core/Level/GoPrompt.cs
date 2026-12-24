namespace BlockOps.Core.Level;

/// <summary>
/// GO prompt that shows the way on once a lock zone is cleared. It blinks, showing for
/// <see cref="CameraTuning.GoBlinkInterval"/>, then hiding as long, in turn, until the left edge of the screen has
/// moved on past the zone by <see cref="CameraTuning.GoScrollFraction"/> of the screen width.
/// </summary>
public sealed class GoPrompt
{
    private float _goneAt;
    private float _time;

    /// <summary>Whether the prompt is up. It blinks, so it may be hidden for the moment.</summary>
    public bool IsUp { get; private set; }

    /// <summary>Whether the prompt shows at the moment.</summary>
    public bool IsVisible => IsUp && (int)(_time / CameraTuning.GoBlinkInterval) % 2 == 0;

    /// <summary>
    /// Puts the prompt up as the lock zone that stopped the left edge of the screen at <paramref name="stop"/> is
    /// cleared.
    /// </summary>
    public void Show(float stop, float screenWidth)
    {
        IsUp = true;
        _goneAt = stop + (screenWidth * CameraTuning.GoScrollFraction);
        _time = 0;
    }

    /// <summary>
    /// Moves the blink on by <paramref name="delta"/> seconds, and takes the prompt down once the left edge of the
    /// screen, at <paramref name="left"/>, has moved on far enough.
    /// </summary>
    public void Step(float left, float delta)
    {
        _time += delta;
        IsUp = IsUp && left < _goneAt;
    }

    /// <summary>Takes the prompt down at once, as the debug console does when it moves the screen elsewhere.</summary>
    public void Hide() => IsUp = false;
}
