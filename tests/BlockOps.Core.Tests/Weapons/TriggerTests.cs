using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class TriggerTests
{
    private const float Frame = 1f / 60;

    private static readonly WeaponStats Pistol = WeaponTuning.Pistol;

    /// <summary>The fire interval of the pistol, in frames.</summary>
    private static readonly int IntervalFrames = (int)MathF.Round(Pistol.FireInterval / Frame);

    /// <summary>How many frames a press stays buffered, counting the frame of the press.</summary>
    private static readonly int ShotBufferFrames = (int)MathF.Round(WeaponTuning.ShotBufferTime / Frame);

    [Test]
    public void Step_OnePress_FiresOnce()
    {
        var shots = FiringFrames(frames: 60, pressed: frame => frame == 0);

        Assert.That(shots, Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void Step_TapFasterThanTheFireRate_FiresOncePerFireInterval()
    {
        var shots = FiringFrames(frames: 60, pressed: frame => frame % 2 == 0);

        Assert.That(shots, Is.EqualTo(Enumerable.Range(0, 60).Where(frame => frame % IntervalFrames == 0)));
    }

    [TestCase(1)]
    [TestCase(5)]
    public void Step_PressDuringTheCooldown_FiresWhenTheCooldownEnds(int pressFrame)
    {
        var shots = FiringFrames(frames: 60, pressed: frame => frame == 0 || frame == pressFrame);

        Assert.That(shots, Is.EqualTo(new[] { 0, IntervalFrames }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Step_PressWithMaxShotsOnScreen_FiresOnlyIfOneLeavesWithinTheShotBuffer(bool withinTheShotBuffer)
    {
        var leavingFrame = withinTheShotBuffer ? ShotBufferFrames - 1 : ShotBufferFrames;

        var shots = FiringFrames(
            frames: 30,
            pressed: frame => frame == 0,
            shotsOnScreen: frame => frame < leavingFrame ? Pistol.MaxShotsOnScreen : Pistol.MaxShotsOnScreen - 1);

        Assert.That(shots, Is.EqualTo(withinTheShotBuffer ? new[] { leavingFrame } : []));
    }

    /// <summary>Runs the pistol's trigger frame by frame, and returns the frames where it fires.</summary>
    private static List<int> FiringFrames(int frames, Func<int, bool> pressed, Func<int, int>? shotsOnScreen = null)
    {
        var state = default(TriggerState);
        var firing = new List<int>();
        for (var frame = 0; frame < frames; frame++)
        {
            var step = Trigger.Step(state, Pistol, pressed(frame), shotsOnScreen?.Invoke(frame) ?? 0, Frame);
            state = step.State;
            if (step.Fires)
            {
                firing.Add(frame);
            }
        }

        return firing;
    }
}
