using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class GrenadeThrowTests
{
    private const float Frame = 1f / 60;

    /// <summary>The throw interval, in frames.</summary>
    private static readonly int IntervalFrames = (int)MathF.Round(WeaponTuning.GrenadeThrowInterval / Frame);

    /// <summary>How many frames a press stays buffered, counting the frame of the press.</summary>
    private static readonly int PressBufferFrames = (int)MathF.Round(WeaponTuning.ShotBufferTime / Frame);

    [Test]
    public void Step_OnePress_ThrowsOnce()
    {
        var throws = Throws(frames: 60, pressed: frame => frame == 0);

        Assert.That(throws, Is.EqualTo(new[] { 0 }));
    }

    [Test]
    public void Step_TapFasterThanTheThrowRate_ThrowsOncePerThrowInterval()
    {
        var throws = Throws(frames: 90, pressed: frame => frame % 2 == 0);

        Assert.That(throws, Is.EqualTo(new[] { 0, IntervalFrames, 2 * IntervalFrames }));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Step_PressDuringTheCooldown_ThrowsWhenItEndsOnlyWithinTheBuffer(bool withinTheBuffer)
    {
        var pressFrame = IntervalFrames - (withinTheBuffer ? PressBufferFrames - 1 : PressBufferFrames);

        var throws = Throws(frames: 60, pressed: frame => frame == 0 || frame == pressFrame);

        Assert.That(throws, Is.EqualTo(withinTheBuffer ? new[] { 0, IntervalFrames } : new[] { 0 }));
    }

    [Test]
    public void Step_PressWithNoGrenadeLeft_ThrowsNothing()
    {
        var throws = Throws(frames: 60, pressed: frame => frame % 2 == 0, grenadesLeft: 0);

        Assert.That(throws, Is.Empty);
    }

    /// <summary>Steps the throws frame by frame, and returns the frames where a grenade is thrown.</summary>
    private static List<int> Throws(int frames, Func<int, bool> pressed, int grenadesLeft = 10)
    {
        var state = default(GrenadeThrowState);
        var throws = new List<int>();
        for (var frame = 0; frame < frames; frame++)
        {
            var step = GrenadeThrow.Step(state, pressed(frame), grenadesLeft, Frame);
            state = step.State;
            if (step.Throws)
            {
                throws.Add(frame);
            }
        }

        return throws;
    }
}
