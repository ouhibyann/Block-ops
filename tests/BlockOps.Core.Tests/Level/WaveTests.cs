using BlockOps.Core.Level;

namespace BlockOps.Core.Tests.Level;

public class WaveTests
{
    private const float Frame = 1f / 60;
    private const float Interval = 0.5f;

    private static readonly int IntervalFrames = (int)MathF.Round(Interval / Frame);

    [Test]
    public void Step_WithRoom_BringsTheFirstInAtOnceThenOnePerInterval()
    {
        var wave = new Wave(count: 3, Interval, maxAlive: 5);

        var arrivals = Arrivals(wave, alive: 1, frames: 3 * IntervalFrames);

        Assert.That(arrivals, Is.EqualTo(new[] { 1 + IntervalFrames, 1 + (2 * IntervalFrames) }.Prepend(1)));
    }

    [Test]
    public void Step_NoneAlive_BringsTheNextInWithoutWaiting()
    {
        var wave = new Wave(count: 3, Interval, maxAlive: 5);

        var arrivals = Arrivals(wave, alive: 0, frames: 3);

        Assert.That(arrivals, Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void Step_AsManyAliveAsTheCap_WaitsForRoom()
    {
        var wave = new Wave(count: 2, Interval, maxAlive: 2);

        var arrivalsAtTheCap = Arrivals(wave, alive: 2, frames: 2 * IntervalFrames);
        var arrivesOnceThereIsRoom = wave.Step(alive: 1, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(arrivalsAtTheCap, Is.Empty);
            Assert.That(arrivesOnceThereIsRoom, Is.True);
        }
    }

    [Test]
    public void Step_AllCome_BringsNoMoreIn()
    {
        var wave = new Wave(count: 2, Interval, maxAlive: 5);
        Arrivals(wave, alive: 0, frames: 2);

        var arrivals = Arrivals(wave, alive: 0, frames: 2 * IntervalFrames);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(arrivals, Is.Empty);
            Assert.That(wave.Left, Is.Zero);
        }
    }

    /// <summary>
    /// Steps <paramref name="wave"/> for <paramref name="frames"/> frames with <paramref name="alive"/> enemies alive,
    /// and returns the frames on which one comes in, counted from 1.
    /// </summary>
    private static List<int> Arrivals(Wave wave, int alive, int frames) =>
        Enumerable.Range(1, frames).Where(_ => wave.Step(alive, Frame)).ToList();
}
