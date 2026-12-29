using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class TriggerTests
{
    private const float Frame = 1f / 60;

    private static readonly WeaponStats Pistol = WeaponTuning.Pistol;

    /// <summary>The fire interval of the pistol, in frames.</summary>
    private static readonly int IntervalFrames = (int)MathF.Round(Pistol.FireInterval / Frame);

    /// <summary>The time from a slash to the next attack, in frames.</summary>
    private static readonly int SlashIntervalFrames = (int)MathF.Round(WeaponTuning.KnifeSlashInterval / Frame);

    /// <summary>How many frames a press stays buffered, counting the frame of the press.</summary>
    private static readonly int ShotBufferFrames = (int)MathF.Round(WeaponTuning.ShotBufferTime / Frame);

    [Test]
    public void Step_OnePress_FiresOnce()
    {
        var attacks = Attacks(frames: 60, pressed: frame => frame == 0);

        Assert.That(attacks, Is.EqualTo(new[] { (0, Attack.Shot) }));
    }

    [Test]
    public void Step_HoldAnAutomaticWeapon_FiresOncePerFireInterval()
    {
        var weapon = WeaponTuning.HeavyMachineGun;
        var interval = (int)MathF.Round(weapon.FireInterval / Frame);

        var attacks = Attacks(frames: 60, pressed: frame => frame == 0, held: _ => true, weapon: weapon);

        Assert.That(attacks, Is.EqualTo(EveryNthFrame(60, interval, Attack.Shot)));
    }

    [Test]
    public void Step_Flamethrower_BurnsTenUnitsPerSecondOnlyWhileHeld()
    {
        var weapon = new HeldWeapon(new GameEvents());
        weapon.PickUp(WeaponKind.Flamethrower);

        // Even a second press just before the next tick must not burn fuel after release.
        var shots = Attacks(120, frame => frame is 0 or 59, held: frame => frame < 60, weapon: weapon.Stats);
        foreach (var shot in shots)
        {
            weapon.UseRound();
        }

        Assert.That(shots, Is.EqualTo(EveryNthFrame(60, 6, Attack.Shot)));
        Assert.That(weapon.Rounds, Is.EqualTo(40));
    }

    [Test]
    public void Step_HoldThePistol_FiresOnce()
    {
        var attacks = Attacks(frames: 60, pressed: frame => frame == 0, held: _ => true);

        Assert.That(attacks, Is.EqualTo(new[] { (0, Attack.Shot) }));
    }

    [Test]
    public void Step_TapFasterThanTheFireRate_FiresOncePerFireInterval()
    {
        var attacks = Attacks(frames: 60, pressed: frame => frame % 2 == 0);

        Assert.That(attacks, Is.EqualTo(EveryNthFrame(60, IntervalFrames, Attack.Shot)));
    }

    [TestCase(1)]
    [TestCase(5)]
    public void Step_PressDuringTheCooldown_FiresWhenTheCooldownEnds(int pressFrame)
    {
        var attacks = Attacks(frames: 60, pressed: frame => frame == 0 || frame == pressFrame);

        Assert.That(attacks, Is.EqualTo(new[] { (0, Attack.Shot), (IntervalFrames, Attack.Shot) }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Step_PressWithMaxShotsOnScreen_FiresOnlyIfOneLeavesWithinTheShotBuffer(bool withinTheShotBuffer)
    {
        var leavingFrame = withinTheShotBuffer ? ShotBufferFrames - 1 : ShotBufferFrames;

        var attacks = Attacks(
            frames: 30,
            pressed: frame => frame == 0,
            shotsOnScreen: frame => frame < leavingFrame ? Pistol.MaxShotsOnScreen : Pistol.MaxShotsOnScreen - 1);

        Assert.That(attacks, Is.EqualTo(withinTheShotBuffer ? new[] { (leavingFrame, Attack.Shot) } : []));
    }

    [TestCase(true, Attack.Knife)]
    [TestCase(false, Attack.Shot)]
    public void Step_OnePress_SlashesOnlyWithAnEnemyInReach(bool enemyInReach, Attack expected)
    {
        var attacks = Attacks(frames: 60, pressed: frame => frame == 0, enemyInReach: _ => enemyInReach);

        Assert.That(attacks, Is.EqualTo(new[] { (0, expected) }));
    }

    [Test]
    public void Step_TapNextToAnEnemy_SlashesOncePerSlashInterval()
    {
        var attacks = Attacks(frames: 60, pressed: frame => frame % 2 == 0, enemyInReach: _ => true);

        Assert.That(attacks, Is.EqualTo(EveryNthFrame(60, SlashIntervalFrames, Attack.Knife)));
    }

    [Test]
    public void Step_PressSoonAfterASlash_ShootsWhenTheSlashIntervalEnds()
    {
        // The enemy is gone after the first slash, so the second press shoots.
        var attacks = Attacks(
            frames: 60,
            pressed: frame => frame == 0 || frame == SlashIntervalFrames - 1,
            enemyInReach: frame => frame == 0);

        Assert.That(attacks, Is.EqualTo(new[] { (0, Attack.Knife), (SlashIntervalFrames, Attack.Shot) }));
    }

    [Test]
    public void Step_PressNextToAnEnemyWithMaxShotsOnScreen_Slashes()
    {
        var attacks = Attacks(
            frames: 30,
            pressed: frame => frame == 0,
            enemyInReach: _ => true,
            shotsOnScreen: _ => Pistol.MaxShotsOnScreen);

        Assert.That(attacks, Is.EqualTo(new[] { (0, Attack.Knife) }));
    }

    /// <summary>
    /// Runs the trigger of <paramref name="weapon"/>, or else of the pistol, frame by frame, and returns the frames where
    /// it attacks, with the attack.
    /// </summary>
    private static List<(int Frame, Attack Attack)> Attacks(
        int frames,
        Func<int, bool> pressed,
        Func<int, bool>? enemyInReach = null,
        Func<int, int>? shotsOnScreen = null,
        Func<int, bool>? held = null,
        WeaponStats? weapon = null)
    {
        var state = default(TriggerState);
        var attacks = new List<(int Frame, Attack Attack)>();
        for (var frame = 0; frame < frames; frame++)
        {
            var input = new TriggerInput
            {
                Pressed = pressed(frame),
                Held = held?.Invoke(frame) ?? false,
                EnemyInReach = enemyInReach?.Invoke(frame) ?? false,
                ShotsOnScreen = shotsOnScreen?.Invoke(frame) ?? 0,
            };
            var step = Trigger.Step(state, weapon ?? Pistol, input, Frame);
            state = step.State;
            if (step.Attack is { } attack)
            {
                attacks.Add((frame, attack));
            }
        }

        return attacks;
    }

    /// <summary>The attack on every <paramref name="interval"/>th frame, from frame 0 until <paramref name="frames"/>.</summary>
    private static IEnumerable<(int Frame, Attack Attack)> EveryNthFrame(int frames, int interval, Attack attack) =>
        Enumerable.Range(0, frames).Where(frame => frame % interval == 0).Select(frame => (frame, attack));
}
