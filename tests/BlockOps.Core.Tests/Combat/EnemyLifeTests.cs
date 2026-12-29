using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Combat;

public class EnemyLifeTests
{
    private GameEvents _events = null!;
    private List<int> _kills = null!;

    [SetUp]
    public void CountKills()
    {
        _events = new GameEvents();
        _kills = [];
        _events.EnemyKilled += _kills.Add;
    }

    [TestCase(3, new[] { 0, 1, 2, 3 })]
    [TestCase(5, new[] { 0, 0, 1, 1, 2, 3 })]
    [TestCase(8, new[] { 0, 0, 0, 1, 1, 1, 2, 2, 3 })]
    public void Wear_OneHitPointAtATime_ChangesAtEachThird(int health, int[] expected)
    {
        var life = new EnemyLife(health, points: 100, _events);
        var stages = new List<int> { life.Wear };

        for (var hit = 0; hit < health; hit++)
        {
            life.TakeHit(new Hit(Attack.Shot, Damage: 1));
            stages.Add(life.Wear);
        }

        Assert.That(stages, Is.EqualTo(expected));
    }

    [Test]
    public void TakeHit_KillingHit_RaisesEnemyKilledWithItsPoints()
    {
        var life = new EnemyLife(maxHealth: 1, points: 100, _events);

        var outcome = life.TakeHit(new Hit(Attack.Shot, Damage: 1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Killed));
            Assert.That(life.IsDead, Is.True);
            Assert.That(_kills, Is.EqualTo(new[] { 100 }));
        }
    }

    [Test]
    public void TakeHit_OnADeadEnemy_ScoresNoMorePoints()
    {
        var life = new EnemyLife(maxHealth: 1, points: 100, _events);
        life.TakeHit(new Hit(Attack.Shot, Damage: 1));

        var outcome = life.TakeHit(new Hit(Attack.Grenade, Damage: 5));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Ignored));
            Assert.That(_kills, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public void TakeHit_HitThatLeavesHitPoints_RaisesNothing()
    {
        var life = new EnemyLife(maxHealth: 3, points: 100, _events);

        var outcome = life.TakeHit(new Hit(Attack.Shot, Damage: 1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Hurt));
            Assert.That(life.IsDead, Is.False);
            Assert.That(_kills, Is.Empty);
        }
    }

    [Test]
    public void TakeHit_KillingSlash_RaisesKnifeKillToo()
    {
        var knifeKills = 0;
        _events.KnifeKill += () => knifeKills++;
        var life = new EnemyLife(maxHealth: 1, points: 100, _events);

        life.TakeHit(new Hit(Attack.Knife, Damage: 1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(knifeKills, Is.EqualTo(1));
            Assert.That(_kills, Is.EqualTo(new[] { 100 }));
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Constructor_WorthNoPoints_Throws(int points)
    {
        Assert.That(
            () => new EnemyLife(maxHealth: 1, points, _events),
            Throws.InstanceOf<ArgumentOutOfRangeException>());
    }
}
