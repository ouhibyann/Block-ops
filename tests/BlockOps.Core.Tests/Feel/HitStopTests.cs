using BlockOps.Core.Events;
using BlockOps.Core.Feel;

namespace BlockOps.Core.Tests.Feel;

public class HitStopTests
{
    private const float Frame = 1f / 60;

    private GameEvents _events = null!;
    private HitStop _stop = null!;

    [SetUp]
    public void ListenToTheBlows()
    {
        _events = new GameEvents();
        _stop = new HitStop(_events);
    }

    private static IEnumerable<TestCaseData> Blows()
    {
        yield return new TestCaseData((GameEvents events) => events.RaiseKnifeKill(), 5).SetArgDisplayNames("KnifeKill");
        yield return new TestCaseData((GameEvents events) => events.RaiseExploded(1), 6).SetArgDisplayNames("BlastKill");
        yield return new TestCaseData((GameEvents events) => events.RaisePlayerDied(), 12).SetArgDisplayNames("Death");
        yield return new TestCaseData((GameEvents events) => events.RaiseExploded(0), 0).SetArgDisplayNames("Blast");
        yield return new TestCaseData((GameEvents events) => events.RaiseEnemyKilled(100), 0).SetArgDisplayNames("Kill");
    }

    [TestCaseSource(nameof(Blows))]
    public void Step_AfterABlow_StopsTheGameForItsFrames(Action<GameEvents> blow, int frames)
    {
        blow(_events);

        Assert.That(CountStoppedFrames(), Is.EqualTo(frames));
    }

    [Test]
    public void Step_AfterAShorterStopDuringALongerOne_StopsForTheLongerOnly()
    {
        _events.RaisePlayerDied();
        _events.RaiseKnifeKill();

        Assert.That(CountStoppedFrames(), Is.EqualTo(12));
    }

    [Test]
    public void Step_AfterALongerStopDuringAShorterOne_StopsForTheLongerFromItsStart()
    {
        _events.RaiseKnifeKill();
        _stop.Step(Frame);
        _events.RaisePlayerDied();

        Assert.That(CountStoppedFrames(), Is.EqualTo(12));
    }

    /// <summary>Steps until the game goes on, and returns how many frames it was stopped for.</summary>
    private int CountStoppedFrames()
    {
        var frames = 0;
        for (; _stop.IsActive && frames < 60; frames++)
        {
            _stop.Step(Frame);
        }

        return frames;
    }
}
