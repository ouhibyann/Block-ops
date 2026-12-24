using BlockOps.Core.Events;
using BlockOps.Core.Feel;

namespace BlockOps.Core.Tests.Feel;

public class ScreenShakeTests
{
    private const float Frame = 1f / 60;

    private static readonly int ShakeFrames = (int)MathF.Round(FeelTuning.ShakeTime / Frame);

    private GameEvents _events = null!;
    private ScreenShake _shake = null!;

    [SetUp]
    public void RestTheView()
    {
        _events = new GameEvents();
        _shake = new ScreenShake(_events);
    }

    [Test]
    public void Step_WithoutAnExplosion_KeepsTheViewStill()
    {
        Assert.That(StepFrames(10), Is.All.Zero);
    }

    [Test]
    public void Step_AfterAnExplosion_SwingsDownAndUpEveryTwoFrames()
    {
        _events.RaiseExploded(kills: 0);

        var sides = StepFrames(8).Select(Math.Sign);

        Assert.That(sides, Is.EqualTo(new[] { 1, 1, -1, -1, 1, 1, -1, -1 }));
    }

    [Test]
    public void Step_AfterAnExplosion_DiesAwayFromTheFullShakeToNothing()
    {
        _events.RaiseExploded(kills: 0);

        var distances = StepFrames(ShakeFrames + 10).Select(Math.Abs).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(distances, Is.Ordered.Descending);
            Assert.That(distances[0], Is.EqualTo(FeelTuning.ShakePixels));
            Assert.That(distances[ShakeFrames - 1], Is.EqualTo(1));
            Assert.That(distances[ShakeFrames], Is.Zero);
        }
    }

    [Test]
    public void Step_AfterAnotherExplosion_StartsOver()
    {
        _events.RaiseExploded(kills: 0);
        StepFrames(ShakeFrames - 1);

        _events.RaiseExploded(kills: 0);

        Assert.That(StepFrames(1), Is.EqualTo(new[] { FeelTuning.ShakePixels }));
    }

    [Test]
    public void Step_AfterAShotgunBlast_ShakesLessThanAnExplosion()
    {
        _events.RaiseShotgunFired();

        var distances = StepFrames(ShakeFrames).Select(Math.Abs).ToList();

        Assert.That((distances[0], distances[^1]), Is.EqualTo((FeelTuning.JoltPixels, 0)));
    }

    [Test]
    public void Step_ShotgunBlastDuringAnExplosion_KeepsTheStrongerShake()
    {
        _events.RaiseExploded(kills: 0);
        _events.RaiseShotgunFired();

        Assert.That(StepFrames(1), Is.EqualTo(new[] { FeelTuning.ShakePixels }));
    }

    /// <summary>Steps through <paramref name="count"/> frames, and returns how far down the view is in each.</summary>
    private List<int> StepFrames(int count)
    {
        var offsets = new List<int>();
        for (var i = 0; i < count; i++)
        {
            _shake.Step(Frame);
            offsets.Add(_shake.Offset);
        }

        return offsets;
    }
}
