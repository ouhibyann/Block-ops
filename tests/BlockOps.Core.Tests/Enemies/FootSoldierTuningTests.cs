using BlockOps.Core.Enemies;

namespace BlockOps.Core.Tests.Enemies;

public class FootSoldierTuningTests
{
    [Test]
    public void IsRoadkillImmune_EnemiesOnFoot_OnlyProtectsSpecialEnemies()
    {
        var standard = new[] { FootSoldierTuning.Rifleman, FootSoldierTuning.KnifeRusher, FootSoldierTuning.BazookaTrooper };
        var special = new[] { FootSoldierTuning.ShieldTrooper, FootSoldierTuning.Grenadier, FootSoldierTuning.HeavyGunner };

        using (Assert.EnterMultipleScope())
        {
            Assert.That(standard.Select(enemy => enemy.IsRoadkillImmune), Is.All.False);
            Assert.That(special.Select(enemy => enemy.IsRoadkillImmune), Is.All.True);
        }
    }
}
