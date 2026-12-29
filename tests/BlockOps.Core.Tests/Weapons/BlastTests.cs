using System.Drawing;
using System.Numerics;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class BlastTests
{
    private const float Radius = WeaponTuning.GrenadeBlastRadius;
    private const float TargetSize = 16;

    private GameEvents _events = null!;
    private List<int> _multiKills = null!;

    [SetUp]
    public void ListMultiKills()
    {
        _events = new GameEvents();
        _multiKills = [];
        _events.GrenadeMultiKill += _multiKills.Add;
    }

    // Targets around a blast at (0, 0): over the centre, at the radius and just beyond it on the right, at the radius
    // on the left, and just beyond it above.
    [TestCase(-8f, -8f, true)]
    [TestCase(Radius, -8f, true)]
    [TestCase(Radius + 1, -8f, false)]
    [TestCase(-Radius - TargetSize, -8f, true)]
    [TestCase(-8f, -Radius - TargetSize - 1, false)]
    public void Reaches_TargetAround_UpToTheRadiusFromItsNearestEdge(float left, float top, bool expected)
    {
        var blast = new Blast(Vector2.Zero, _events);

        var reaches = blast.Reaches(new RectangleF(left, top, TargetSize, TargetSize));

        Assert.That(reaches, Is.EqualTo(expected));
    }

    // Nearest corners at (20, 20), 28 pixels away, and at (24, 24), 34 pixels away: both within the radius along each
    // axis.
    [TestCase(20f, true)]
    [TestCase(24f, false)]
    public void Reaches_TargetDiagonally_UpToTheRadiusFromItsNearestCorner(float corner, bool expected)
    {
        var blast = new Blast(Vector2.Zero, _events);

        var reaches = blast.Reaches(new RectangleF(corner, corner, TargetSize, TargetSize));

        Assert.That(reaches, Is.EqualTo(expected));
    }

    [TestCase(0f, 6)]
    [TestCase(Radius / 2, 3)]
    [TestCase(Radius, 1)]
    [TestCase(Radius + 1, 0)]
    public void HitAt_RocketImpact_FallsOffToOneAtTheRim(float distance, int damage)
    {
        var blast = new Blast(Vector2.Zero, _events, Attack.Rocket);

        var hit = blast.HitAt(new RectangleF(distance, -8, TargetSize, TargetSize));

        Assert.That(hit?.Damage ?? 0, Is.EqualTo(damage));
    }

    [Test]
    public void End_RocketKillsAGroup_CountsKillsButNotAsAGrenade()
    {
        var blast = new Blast(Vector2.Zero, _events, Attack.Rocket);
        KillEnemies(blast, 4);

        blast.End();

        Assert.That(blast.Kills, Is.EqualTo(4));
        Assert.That(_multiKills, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(WeaponTuning.GrenadeMultiKillMinimum - 1)]
    public void End_FewerKillsThanAMultiKill_RaisesNoGrenadeMultiKill(int kills)
    {
        var blast = new Blast(Vector2.Zero, _events);
        KillEnemies(blast, kills);

        blast.End();

        Assert.That(_multiKills, Is.Empty);
    }

    [TestCase(WeaponTuning.GrenadeMultiKillMinimum)]
    [TestCase(5)]
    public void End_EnoughKillsForAMultiKill_RaisesGrenadeMultiKillOnceWithTheKills(int kills)
    {
        var blast = new Blast(Vector2.Zero, _events);
        KillEnemies(blast, kills);

        blast.End();

        Assert.That(_multiKills, Is.EqualTo(new[] { kills }));
    }

    [TestCase(0)]
    [TestCase(WeaponTuning.GrenadeMultiKillMinimum)]
    public void End_WhateverTheKills_RaisesExplodedOnceWithThem(int kills)
    {
        var explosions = new List<int>();
        _events.Exploded += explosions.Add;
        var blast = new Blast(Vector2.Zero, _events);
        KillEnemies(blast, kills);

        blast.End();

        Assert.That(explosions, Is.EqualTo(new[] { kills }));
    }

    [Test]
    public void End_EnemiesHurtButNotKilled_DoNotCountTowardsAMultiKill()
    {
        var blast = new Blast(Vector2.Zero, _events);
        KillEnemies(blast, WeaponTuning.GrenadeMultiKillMinimum - 1);
        HitRule.Resolve(new Health(WeaponTuning.GrenadeDamage + 1), blast.Hit, _events);

        blast.End();

        Assert.That(_multiKills, Is.Empty);
    }

    /// <summary>Hits <paramref name="count"/> enemies with 1 hit point with the blast, as enemies resolve hits.</summary>
    private void KillEnemies(Blast blast, int count)
    {
        for (var i = 0; i < count; i++)
        {
            HitRule.Resolve(new Health(1), blast.Hit, _events);
        }
    }
}
