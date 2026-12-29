using BlockOps.Core.Events;

namespace BlockOps.Core.Combat;

/// <summary>
/// Life of an enemy: its <see cref="Health"/>, and the points that killing it scores. Each hit of the player's attacks
/// goes through <see cref="HitRule.Resolve"/>, which keeps track of the style kills, and the hit that kills raises
/// <see cref="GameEvents.EnemyKilled"/> with the points. A dead enemy ignores hits, so its points come once.
/// </summary>
public sealed class EnemyLife
{
    /// <summary>Stages of wear that an enemy goes through before it dies, the first one whole.</summary>
    public const int WearStages = 3;

    private readonly Health _health;
    private readonly GameEvents _events;

    /// <summary>
    /// Life of an enemy with <paramref name="maxHealth"/> hit points, at least 1, worth <paramref name="points"/>, at
    /// least 1.
    /// </summary>
    public EnemyLife(int maxHealth, int points, GameEvents events)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(points, 1);
        _health = new Health(maxHealth);
        _events = events;
        Points = points;
    }

    /// <summary>Points that killing the enemy scores.</summary>
    public int Points { get; }

    public bool IsDead => _health.IsDead;

    /// <summary>
    /// How worn the enemy is: 0 while more than two thirds of its health is left, then 1, then 2 in its last third, and
    /// <see cref="WearStages"/> once dead.
    /// </summary>
    public int Wear => WearStages * (_health.Max - _health.Current) / _health.Max;

    /// <summary>Takes <paramref name="hit"/>, which raises <see cref="GameEvents.EnemyKilled"/> if it kills.</summary>
    public HitOutcome TakeHit(Hit hit)
    {
        var outcome = HitRule.Resolve(_health, hit, _events);
        if (outcome == HitOutcome.Killed)
        {
            _events.RaiseEnemyKilled(Points);
        }

        return outcome;
    }
}
