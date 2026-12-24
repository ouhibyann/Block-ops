using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Weapons;

public class GrenadeFuseTests
{
    private const float Frame = 1f / 60;

    /// <summary>The fuse time, in frames.</summary>
    private static readonly int FuseFrames = (int)MathF.Round(WeaponTuning.GrenadeFuseTime / Frame);

    [Test]
    public void Burn_FrameByFrame_BurnsOutOnTheFrameThatEndsTheFuseTime()
    {
        var fuse = new GrenadeFuse();

        var frames = FramesToBurnOut(fuse);

        Assert.That(frames, Is.EqualTo(FuseFrames));
    }

    /// <summary>
    /// Burns <paramref name="fuse"/> frame by frame, and returns how many frames it takes to burn out, giving up after
    /// twice the fuse time.
    /// </summary>
    private static int FramesToBurnOut(GrenadeFuse fuse)
    {
        var frames = 0;
        while (!fuse.HasBurntOut && frames < 2 * FuseFrames)
        {
            fuse.Burn(Frame);
            frames++;
        }

        return frames;
    }
}
