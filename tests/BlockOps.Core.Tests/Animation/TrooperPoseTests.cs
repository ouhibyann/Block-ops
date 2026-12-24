using System.Numerics;
using BlockOps.Core.Animation;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Animation;

public class TrooperPoseTests
{
    private const float Frame = 1f / 60;

    /// <summary>Vertical speed of a body resting on the floor: gravity presses it against the floor.</summary>
    private const float PressedOnTheFloor = 15f;

    [TestCase(0f, LegsPose.Idle)]
    [TestCase(90f, LegsPose.Run)]
    [TestCase(-90f, LegsPose.Run)]
    public void Legs_OnTheFloor_RunOnlyWhileMoving(float velocityX, LegsPose expected)
    {
        var legs = TrooperPose.Legs(crouching: false, onFloor: true, new Vector2(velocityX, PressedOnTheFloor));

        Assert.That(legs, Is.EqualTo(expected));
    }

    [TestCase(-200f, LegsPose.Jump)]
    [TestCase(0f, LegsPose.Fall)]
    [TestCase(150f, LegsPose.Fall)]
    public void Legs_InTheAir_JumpGoingUpAndFallComingDown(float velocityY, LegsPose expected)
    {
        var legs = TrooperPose.Legs(crouching: false, onFloor: false, new Vector2(90, velocityY));

        Assert.That(legs, Is.EqualTo(expected));
    }

    [TestCase(true, 0f, LegsPose.Crouch)]
    [TestCase(true, 40f, LegsPose.Crawl)]
    [TestCase(false, 40f, LegsPose.Crouch)]
    public void Legs_Crouched_CrawlOnlyWhileMovingOnTheFloor(bool onFloor, float velocityX, LegsPose expected)
    {
        // Crouched in the air: walked off a ledge under a low ceiling, where the player can't stand up.
        var legs = TrooperPose.Legs(crouching: true, onFloor, new Vector2(velocityX, PressedOnTheFloor));

        Assert.That(legs, Is.EqualTo(expected));
    }

    [TestCase(LegsPose.Idle)]
    [TestCase(LegsPose.Jump)]
    [TestCase(LegsPose.Fall)]
    [TestCase(LegsPose.Crouch)]
    [TestCase(LegsPose.Crawl)]
    public void TorsoOffset_LegsNotRunning_IsNone(LegsPose legs)
    {
        var offsets = Enumerable.Range(0, 4).Select(frame => TrooperPose.TorsoOffset(legs, frame));

        Assert.That(offsets, Is.All.Zero);
    }

    [Test]
    public void TorsoOffset_LegsRunning_RidesUpWithoutSinkingIntoThem()
    {
        var offsets = Enumerable.Range(0, TrooperPose.RunBob.Count)
            .Select(frame => TrooperPose.TorsoOffset(LegsPose.Run, frame)).ToList();

        Assert.That(offsets, Is.All.LessThanOrEqualTo(0));
        Assert.That(offsets, Has.Some.LessThan(0));
    }

    [TestCase(Attack.Shot, false, ArmsAction.Shoot, TrooperPose.ShootShowTime)]
    [TestCase(Attack.Knife, false, ArmsAction.Slash, TrooperPose.SlashShowTime)]
    [TestCase(null, true, ArmsAction.Throw, TrooperPose.ThrowShowTime)]
    public void Arms_OneAction_ShowsForItsShowTimeThenNone(
        Attack? attack, bool throws, ArmsAction action, float showTime)
    {
        var showFrames = Frames(showTime);

        var (shown, starts) = Show(frames: 30, frame => frame == 0 ? attack : null, frame => frame == 0 && throws);

        Assert.That(shown, Is.EqualTo(Enumerable.Repeat(action, showFrames)
            .Concat(Enumerable.Repeat(ArmsAction.None, 30 - showFrames))));
        Assert.That(starts, Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void Arms_BlastOfTheShotgun_ShowsUntilItIsPumped()
    {
        var showFrames = Frames(TrooperPose.PumpShowTime);

        var (shown, _) = Show(
            frames: 30, frame => frame == 0 ? Attack.Shot : null, weapon: WeaponKind.Shotgun);

        Assert.That(shown, Is.EqualTo(Enumerable.Repeat(ArmsAction.Shoot, showFrames)
            .Concat(Enumerable.Repeat(ArmsAction.None, 30 - showFrames))));
    }

    [TestCase(Attack.Shot)]
    [TestCase(Attack.Knife)]
    public void Arms_AttackAndThrowOnTheSameFrame_ShowTheThrow(Attack attack)
    {
        var (shown, _) = Show(frames: 1, _ => attack, _ => true);

        Assert.That(shown, Is.EqualTo(new[] { ArmsAction.Throw }));
    }

    [Test]
    public void Arms_ActionWhileShowingAnother_ShowsTheNewOneForItsShowTime()
    {
        var (shown, starts) = Show(frames: 30, frame => frame switch
        {
            0 => Attack.Shot,
            3 => Attack.Knife,
            _ => null,
        });

        var slashEnd = 3 + Frames(TrooperPose.SlashShowTime);
        Assert.That(shown.Take(3), Is.All.EqualTo(ArmsAction.Shoot));
        Assert.That(shown.Take(slashEnd).Skip(3), Is.All.EqualTo(ArmsAction.Slash));
        Assert.That(shown.Skip(slashEnd), Is.All.EqualTo(ArmsAction.None));
        Assert.That(starts, Is.EqualTo(new[] { 0, 3 }));
    }

    [Test]
    public void Arms_ShotsAtTheFireRate_StartEachShotOverTheLast()
    {
        // At the pistol's fire rate, the next shot comes as the last one ends.
        var interval = Frames(WeaponTuning.Pistol.FireInterval);

        var (shown, starts) = Show(frames: 3 * interval, frame => frame % interval == 0 ? Attack.Shot : null);

        Assert.That(shown, Is.All.EqualTo(ArmsAction.Shoot));
        Assert.That(starts, Is.EqualTo(new[] { 0, interval, 2 * interval }));
    }

    /// <summary>A time, in frames.</summary>
    private static int Frames(float time) => (int)MathF.Round(time / Frame);

    /// <summary>
    /// Steps the arms frame by frame, with the attack and the throw of each frame and the weapon in hand, and returns
    /// what they show at each frame and the frames where an action starts.
    /// </summary>
    private static (List<ArmsAction> Shown, List<int> Starts) Show(
        int frames, Func<int, Attack?> attack, Func<int, bool>? throws = null, WeaponKind weapon = WeaponKind.Pistol)
    {
        var state = default(ArmsState);
        var shown = new List<ArmsAction>();
        var starts = new List<int>();
        for (var frame = 0; frame < frames; frame++)
        {
            var step = TrooperPose.Arms(state, weapon, attack(frame), throws?.Invoke(frame) ?? false, Frame);
            state = step.State;
            shown.Add(state.Action);
            if (step.Starts)
            {
                starts.Add(frame);
            }
        }

        return (shown, starts);
    }
}
