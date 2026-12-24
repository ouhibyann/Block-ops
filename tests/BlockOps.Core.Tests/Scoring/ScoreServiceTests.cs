using BlockOps.Core.Events;
using BlockOps.Core.Scoring;

namespace BlockOps.Core.Tests.Scoring;

public class ScoreServiceTests
{
    private GameEvents _events = null!;
    private ScoreService _score = null!;
    private List<int> _changes = null!;

    [SetUp]
    public void TrackTheScore()
    {
        _events = new GameEvents();
        _score = new ScoreService(_events);
        _changes = [];
        _events.ScoreChanged += _changes.Add;
    }

    [Test]
    public void EnemyKilled_AddsItsPointsAndRaisesScoreChanged()
    {
        _events.RaiseEnemyKilled(100);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_score.Total, Is.EqualTo(100));
            Assert.That(_changes, Is.EqualTo(new[] { 100 }));
        }
    }

    [Test]
    public void EnemyKilled_SeveralKills_AddUp()
    {
        _events.RaiseEnemyKilled(100);
        _events.RaiseEnemyKilled(250);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_score.Total, Is.EqualTo(350));
            Assert.That(_changes, Is.EqualTo(new[] { 100, 350 }));
        }
    }
}
