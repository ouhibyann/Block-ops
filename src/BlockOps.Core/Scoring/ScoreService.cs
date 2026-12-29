using BlockOps.Core.Events;

namespace BlockOps.Core.Scoring;

/// <summary>
/// The player's score. It adds the points of each enemy killed, which <see cref="GameEvents.EnemyKilled"/> gives, and
/// those of what he picks up, and raises <see cref="GameEvents.ScoreChanged"/> with the new score.
/// </summary>
public sealed class ScoreService
{
    /// <summary>Style points on top of the enemy's own value.</summary>
    public const int RoadkillBonus = 100;

    private readonly GameEvents _events;

    /// <summary>A score of 0 that counts the kills that <paramref name="events"/> report from now on.</summary>
    public ScoreService(GameEvents events)
    {
        _events = events;
        _events.EnemyKilled += Add;
        _events.Roadkill += () => Add(RoadkillBonus);
    }

    /// <summary>Points scored so far.</summary>
    public int Total { get; private set; }

    /// <summary>Adds <paramref name="points"/> to the score.</summary>
    public void Add(int points)
    {
        Total += points;
        _events.RaiseScoreChanged(Total);
    }
}
