using BlockOps.Core.Combat;

namespace BlockOps.Core.Tests.Combat;

public class HealthTests
{
    [Test]
    public void TakeHit_LessThanTheHitPointsLeft_HurtsWithoutKilling()
    {
        var health = new Health(5);

        var outcome = health.TakeHit(2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Hurt));
            Assert.That(health.Current, Is.EqualTo(3));
            Assert.That(health.IsDead, Is.False);
        }
    }

    [TestCase(1)]
    [TestCase(4)]
    public void TakeHit_AtLeastTheHitPointsLeft_KillsAtZero(int damage)
    {
        var health = new Health(1);

        var outcome = health.TakeHit(damage);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Killed));
            Assert.That(health.Current, Is.Zero);
            Assert.That(health.IsDead, Is.True);
        }
    }

    [Test]
    public void TakeHit_WhenDead_IsIgnored()
    {
        var health = new Health(1);
        health.TakeHit(1);

        var outcome = health.TakeHit(1);

        Assert.That(outcome, Is.EqualTo(HitOutcome.Ignored));
    }

    [Test]
    public void Restore_WhenDead_RefillsTheHitPoints()
    {
        var health = new Health(5);
        health.TakeHit(5);

        health.Restore();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(health.Current, Is.EqualTo(5));
            Assert.That(health.IsDead, Is.False);
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Constructor_MaxBelowOne_ThrowsArgumentOutOfRange(int max)
    {
        Assert.That(() => new Health(max), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void TakeHit_DamageBelowOne_ThrowsArgumentOutOfRange(int damage)
    {
        var health = new Health(5);

        Assert.That(() => health.TakeHit(damage), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
