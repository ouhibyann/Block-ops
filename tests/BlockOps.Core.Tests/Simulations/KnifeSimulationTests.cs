using System.Drawing;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Simulations;

/// <summary>
/// The player's knife against an enemy, frame by frame, wired as in the game: the reach decides whether shoot slashes,
/// the trigger paces the slashes, and each slash resolves a hit on the enemy's health.
/// </summary>
public class KnifeSimulationTests
{
    private const float Frame = 1f / 60;

    /// <summary>A standing player's body facing right, with its feet at (0, 0).</summary>
    private static readonly RectangleF Body = new(-6, -30, 12, 30);

    /// <summary>An enemy's hurtbox, 2 pixels in front of the player.</summary>
    private static readonly RectangleF Enemy = new(Body.Right + 2, -34, 16, 34);

    [TestCase(1)]
    [TestCase(5)]
    public void TapShoot_NextToAnEnemy_RaisesKnifeKillOnceOnTheKillingSlash(int enemyHitPoints)
    {
        var health = new Health(enemyHitPoints);
        var events = new GameEvents();
        var trigger = default(TriggerState);
        var knifeKillFrames = new List<int>();
        var frame = 0;
        events.KnifeKill += () => knifeKillFrames.Add(frame);

        for (; frame < 120; frame++)
        {
            var input = new TriggerInput
            {
                Pressed = frame % 2 == 0,
                // A dead enemy is no longer a target: the next presses shoot.
                EnemyInReach = !health.IsDead && Knife.Reaches(Body, Facing.Right, Enemy),
            };
            var step = Trigger.Step(trigger, WeaponTuning.Pistol, input, Frame);
            trigger = step.State;
            if (step.Attack == Attack.Knife)
            {
                HitRule.Resolve(health, new Hit(Attack.Knife, WeaponTuning.KnifeDamage), events);
            }
        }

        // One slash per slash interval, each taking 1 hit point.
        var slashIntervalFrames = (int)MathF.Round(WeaponTuning.KnifeSlashInterval / Frame);
        Assert.That(knifeKillFrames, Is.EqualTo(new[] { (enemyHitPoints - 1) * slashIntervalFrames }));
    }
}
