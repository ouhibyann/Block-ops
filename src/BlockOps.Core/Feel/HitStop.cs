using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Feel;

/// <summary>
/// Stop that shows the weight of a blow: the game freezes for a moment as the knife kills, for a little longer as an
/// explosion kills, and for longer still as the player dies. Stops don't add up: one that starts during another only
/// makes up the time it lasts longer. A kill by a shot stops nothing: shots kill too often, and from too far away.
/// </summary>
public sealed class HitStop
{
    private float _timeLeft;

    /// <summary>A game that goes on until the next blow that <paramref name="events"/> report.</summary>
    public HitStop(GameEvents events)
    {
        events.KnifeKill += () => Stop(FeelTuning.KnifeKillStop);
        events.Exploded += kills => Stop(kills > 0 ? FeelTuning.BlastKillStop : 0);
        events.PlayerDied += () => Stop(FeelTuning.DeathStop);
    }

    /// <summary>Whether the game is stopped.</summary>
    public bool IsActive => _timeLeft > 0;

    /// <summary>Counts the stop down by <paramref name="delta"/> seconds: real ones, as the game is stopped.</summary>
    public void Step(float delta) => _timeLeft = Timers.CountDown(_timeLeft, delta);

    private void Stop(float time) => _timeLeft = MathF.Max(_timeLeft, time);
}
