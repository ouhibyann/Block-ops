using System.Numerics;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Combat;

public class HitRuleTests
{
    private GameEvents _events = null!;
    private int _knifeKills;

    [SetUp]
    public void CountKnifeKills()
    {
        _events = new GameEvents();
        _knifeKills = 0;
        _events.KnifeKill += () => _knifeKills++;
    }

    [TestCase(Attack.Knife, 1)]
    [TestCase(Attack.Shot, 0)]
    [TestCase(Attack.Grenade, 0)]
    public void Resolve_KillingHit_RaisesKnifeKillOnlyForASlash(Attack attack, int expectedKnifeKills)
    {
        var outcome = HitRule.Resolve(new Health(1), new Hit(attack, Damage: 1), _events);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Killed));
            Assert.That(_knifeKills, Is.EqualTo(expectedKnifeKills));
        }
    }

    [Test]
    public void Resolve_SlashThatLeavesHitPoints_RaisesNothing()
    {
        var outcome = HitRule.Resolve(new Health(5), new Hit(Attack.Knife, Damage: 1), _events);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Hurt));
            Assert.That(_knifeKills, Is.Zero);
        }
    }

    [Test]
    public void Resolve_SlashOnADeadEnemy_RaisesNothing()
    {
        var health = new Health(1);
        health.TakeHit(1);

        var outcome = HitRule.Resolve(health, new Hit(Attack.Knife, Damage: 1), _events);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Ignored));
            Assert.That(_knifeKills, Is.Zero);
        }
    }

    [TestCase(WeaponTuning.GrenadeDamage, 1)]
    [TestCase(WeaponTuning.GrenadeDamage + 1, 0)]
    public void Resolve_GrenadeHit_CountsOnlyAKillTowardsTheBlast(int enemyHitPoints, int expectedKills)
    {
        var blast = new Blast(Vector2.Zero, _events);

        HitRule.Resolve(new Health(enemyHitPoints), blast.Hit, _events);

        Assert.That(blast.Kills, Is.EqualTo(expectedKills));
    }

    [Test]
    public void Resolve_GrenadeHitOnADeadEnemy_CountsNoKill()
    {
        var blast = new Blast(Vector2.Zero, _events);
        var health = new Health(1);
        health.TakeHit(1);

        HitRule.Resolve(health, blast.Hit, _events);

        Assert.That(blast.Kills, Is.Zero);
    }
}
