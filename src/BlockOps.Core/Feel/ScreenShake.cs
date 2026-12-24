using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Feel;

/// <summary>
/// Shake that each explosion gives the view: down and up in turn, every <see cref="FeelTuning.ShakeSwing"/>, by whole
/// pixels, from <see cref="FeelTuning.ShakePixels"/> to nothing over <see cref="FeelTuning.ShakeTime"/>. Another
/// explosion meanwhile starts it over. A blast of the player's shotgun gives a smaller one, unless the view shakes
/// harder already.
/// </summary>
public sealed class ScreenShake
{
    private int _pixels;
    private float _time = 1;
    private float _timeLeft;
    private float _swingLeft;
    private int _side;

    /// <summary>A view at rest, which the blasts that <paramref name="events"/> report shake from now on.</summary>
    public ScreenShake(GameEvents events)
    {
        events.Exploded += _ => Start(FeelTuning.ShakePixels, FeelTuning.ShakeTime);
        events.ShotgunFired += () =>
        {
            if (Strength < FeelTuning.JoltPixels)
            {
                Start(FeelTuning.JoltPixels, FeelTuning.JoltTime);
            }
        };
    }

    /// <summary>How far down the view is moved, in pixels: up if negative.</summary>
    public int Offset { get; private set; }

    /// <summary>How far the view swings at the moment, in pixels.</summary>
    private int Strength => (int)MathF.Ceiling(_pixels * _timeLeft / _time);

    /// <summary>
    /// Moves the view for the next <paramref name="delta"/> seconds: real ones, for the view to shake even while the
    /// <see cref="HitStop"/> of the explosion stops the game.
    /// </summary>
    public void Step(float delta)
    {
        Offset = _side * Strength;
        _timeLeft = Timers.CountDown(_timeLeft, delta);
        _swingLeft = Timers.CountDown(_swingLeft, delta);
        if (_swingLeft == 0)
        {
            _swingLeft = FeelTuning.ShakeSwing;
            _side = -_side;
        }
    }

    private void Start(int pixels, float time)
    {
        _pixels = pixels;
        _time = time;
        _timeLeft = time;
        _swingLeft = FeelTuning.ShakeSwing;
        _side = 1;
    }
}
