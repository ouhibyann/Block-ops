using BlockOps.Core.Weapons;

namespace BlockOps.Core.Combat;

/// <summary>
/// The offer to go on once the game is over: as long as a continue is left, the player has
/// <see cref="LifeTuning.ContinueTime"/> to take it.
/// </summary>
public sealed class ContinueOffer
{
    private float _timeLeft;
    private float _delayLeft;

    /// <summary>
    /// Offers up to <paramref name="continues"/> continues, one each time the game is over, or null for as many as the
    /// player wants.
    /// </summary>
    public ContinueOffer(int? continues) => Left = continues;

    /// <summary>Continues left, counting the one on offer, or null when they never run out.</summary>
    public int? Left { get; private set; }

    /// <summary>Whether a continue is on offer.</summary>
    public bool IsOpen => _timeLeft > 0;

    /// <summary>Whole seconds left to take the continue on offer, or 0 with none.</summary>
    public int Seconds => (int)MathF.Ceiling(_timeLeft);

    /// <summary>
    /// Whether the player's answer counts, whatever it is: only from <see cref="LifeTuning.AnswerDelay"/> on.
    /// </summary>
    public bool TakesAnswers => _delayLeft <= 0;

    /// <summary>The game is over: offers a continue, if one is left.</summary>
    public void Open()
    {
        _timeLeft = Left is 0 ? 0 : LifeTuning.ContinueTime;
        _delayLeft = LifeTuning.AnswerDelay;
    }

    /// <summary>The player takes the continue on offer.</summary>
    /// <exception cref="InvalidOperationException">No continue is on offer.</exception>
    public void Take()
    {
        if (!IsOpen)
        {
            throw new InvalidOperationException("No continue is on offer.");
        }

        Left--;
        _timeLeft = 0;
    }

    /// <summary>Counts <paramref name="delta"/> seconds down. The offer closes once its time is over.</summary>
    public void Step(float delta)
    {
        _timeLeft = Timers.CountDown(_timeLeft, delta);
        _delayLeft = Timers.CountDown(_delayLeft, delta);
    }
}
