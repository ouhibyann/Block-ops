using BlockOps.Core.Level;
using BlockOps.Core.Movement;

namespace BlockOps.Core.Tests.Level;

public class ScrollRuleTests
{
    private const float Frame = 1f / 60;
    private const float ScreenWidth = 384;
    private const float NoStop = float.MaxValue;

    /// <summary>How far the scroll line is from the left edge of the screen.</summary>
    private const float ScrollLine = ScreenWidth * CameraTuning.ScrollLine;

    [Test]
    public void Follow_PlayerShortOfTheScrollLine_StaysPut()
    {
        var left = ScrollRule.Follow(100, 100 + ScrollLine - 1, ScreenWidth, NoStop, Frame);

        Assert.That(left, Is.EqualTo(100));
    }

    [Test]
    public void Follow_PlayerRunningPastTheScrollLine_ScrollsToKeepHimOnIt()
    {
        // One frame of running past the line.
        const float past = MovementTuning.RunSpeed * Frame;

        var left = ScrollRule.Follow(100, 100 + ScrollLine + past, ScreenWidth, NoStop, Frame);

        Assert.That(left, Is.EqualTo(100 + past).Within(0.001f));
    }

    [Test]
    public void Follow_PlayerFarPastTheScrollLine_ScrollsAtTheMaxScrollSpeed()
    {
        var left = ScrollRule.Follow(100, 100 + ScreenWidth, ScreenWidth, NoStop, Frame);

        Assert.That(left, Is.EqualTo(100 + (CameraTuning.MaxScrollSpeed * Frame)).Within(0.001f));
    }

    [Test]
    public void Follow_PlayerBackAtTheLeftEdge_NeverScrollsBack()
    {
        var left = ScrollRule.Follow(100, 106, ScreenWidth, NoStop, Frame);

        Assert.That(left, Is.EqualTo(100));
    }

    [Test]
    public void Follow_PlayerPushingPastTheStop_StopsThere()
    {
        var left = ScrollRule.Follow(199, 199 + ScreenWidth, ScreenWidth, 200, Frame);

        Assert.That(left, Is.EqualTo(200));
    }

    [Test]
    public void Follow_StopBehindTheScreen_StaysPut()
    {
        var left = ScrollRule.Follow(250, 250 + ScreenWidth, ScreenWidth, 200, Frame);

        Assert.That(left, Is.EqualTo(250));
    }
}
