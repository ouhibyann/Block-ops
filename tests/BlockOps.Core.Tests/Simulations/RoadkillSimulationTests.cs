using BlockOps.Core.Combat;
using BlockOps.Core.Enemies;
using BlockOps.Core.Events;
using BlockOps.Core.Scoring;
using BlockOps.Core.Vehicles;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Simulations;

public class RoadkillSimulationTests
{
    private GameEvents _events = null!;
    private TankDrive _tank = null!;
    private ScoreService _score = null!;
    private PlayerLife _player = null!;

    [SetUp]
    public void SetUp()
    {
        _events = new GameEvents();
        _tank = new TankDrive(_events);
        _score = new ScoreService(_events);
        _player = new PlayerLife(_events, new GrenadeSupply(_events));
    }

    [TestCaseSource(nameof(Soldiers))]
    public void Resolve_ContactWithSoldier_KillsOrBounces(FootSoldierTuning tuning, RoadkillOutcome expected)
    {
        _tank.Enter(_player);
        var soldier = new Target(tuning.IsRoadkillImmune, tuning.MaxHealth, tuning.Points, _events);

        var outcome = RoadkillRule.Resolve(_tank, soldier);
        var motion = _tank.Step(default, true, 1f / 60);

        var killed = expected == RoadkillOutcome.Kill;
        Assert.That(outcome, Is.EqualTo(expected));
        Assert.That(soldier.IsDead, Is.EqualTo(killed));
        Assert.That(_tank.Armour, Is.EqualTo(killed ? 3 : 2));
        Assert.That(motion.Speed < 0, Is.EqualTo(!killed));
        Assert.That(_score.Total, Is.EqualTo(killed ? tuning.Points + ScoreService.RoadkillBonus : 0));
    }

    [TestCase(40, TestName = "Resolve_MiniBoss_LeavesHealthUntouched")]
    [TestCase(100, TestName = "Resolve_Boss_LeavesHealthUntouched")]
    public void Resolve_Boss_LeavesHealthUntouched(int health)
    {
        _tank.Enter(_player);
        var boss = new Target(true, health, 5000, _events);

        var outcome = RoadkillRule.Resolve(_tank, boss, offsetX: -20);

        Assert.That(outcome, Is.EqualTo(RoadkillOutcome.Bounce));
        Assert.That(boss.Health.Current, Is.EqualTo(health));
        Assert.That(_tank.Step(default, true, 1f / 60).Speed, Is.GreaterThan(0));
        Assert.That(_tank.Armour, Is.EqualTo(2));
        Assert.That(_score.Total, Is.Zero);
    }

    [Test]
    public void Resolve_ParkedTankOrDeadTarget_NoExtraPoints()
    {
        var soldier = new Target(false, 1, 100, _events);
        var parked = RoadkillRule.Resolve(_tank, soldier);
        _tank.Enter(_player);

        RoadkillRule.Resolve(_tank, soldier);
        var again = RoadkillRule.Resolve(_tank, soldier);

        Assert.That(parked, Is.EqualTo(RoadkillOutcome.None));
        Assert.That(again, Is.EqualTo(RoadkillOutcome.None));
        Assert.That(_score.Total, Is.EqualTo(100 + ScoreService.RoadkillBonus));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Resolve_LaunchedIntoArmour_TurnsBackWithoutAnExplosiveHit(bool ejectOnContact)
    {
        _tank.Enter(_player);
        if (!ejectOnContact)
        {
            _tank.Step(new TankInput { Eject = true }, true, 0.1f);
        }

        var enemy = new Target(true, 3, 300, _events);

        RoadkillRule.Resolve(_tank, enemy, offsetX: 15);
        var roll = _tank.Step(new TankInput { Eject = ejectOnContact }, true, 0.1f);

        Assert.That(_tank.Phase, Is.EqualTo(TankPhase.Launched));
        Assert.That(_tank.Deflected, Is.True);
        Assert.That(roll.Speed, Is.LessThan(0));
        Assert.That(_tank.Armour, Is.EqualTo(2));
        Assert.That(enemy.Health.Current, Is.EqualTo(3));
    }

    private static IEnumerable<TestCaseData> Soldiers()
    {
        yield return new TestCaseData(FootSoldierTuning.Rifleman, RoadkillOutcome.Kill).SetName("Resolve_Rifleman_Kill");
        yield return new TestCaseData(FootSoldierTuning.KnifeRusher, RoadkillOutcome.Kill).SetName("Resolve_Rusher_Kill");
        yield return new TestCaseData(FootSoldierTuning.BazookaTrooper, RoadkillOutcome.Kill).SetName("Resolve_Bazooka_Kill");
        yield return new TestCaseData(FootSoldierTuning.Rifleman, RoadkillOutcome.Kill).SetName("Resolve_Paratrooper_Kill");
        yield return new TestCaseData(FootSoldierTuning.ShieldTrooper, RoadkillOutcome.Bounce).SetName("Resolve_Shield_Bounce");
        yield return new TestCaseData(FootSoldierTuning.Grenadier, RoadkillOutcome.Bounce).SetName("Resolve_Grenadier_Bounce");
        yield return new TestCaseData(FootSoldierTuning.HeavyGunner, RoadkillOutcome.Bounce).SetName("Resolve_Gunner_Bounce");
    }

    private sealed class Target(bool immune, int health, int points, GameEvents events) : IRoadTarget
    {
        public Health Health { get; } = new(health);

        public bool IsDead => Health.IsDead;

        public bool IsRoadkillImmune => immune;

        public void Kill()
        {
            if (Health.TakeHit(int.MaxValue) == HitOutcome.Killed)
            {
                events.RaiseEnemyKilled(points);
            }
        }
    }
}
