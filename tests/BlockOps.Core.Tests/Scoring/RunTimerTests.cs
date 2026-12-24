using BlockOps.Core.Events;
using BlockOps.Core.Scoring;

namespace BlockOps.Core.Tests.Scoring;

public class RunTimerTests
{
    private GameEvents _events = null!;
    private RunTimer _timer = null!;
    private List<int> _changes = null!;

    [SetUp]
    public void TrackTheTimer()
    {
        _events = new GameEvents();
        _timer = new RunTimer(_events);
        _changes = [];
        _events.RunTimeChanged += _changes.Add;
    }

    [Test]
    public void Step_WithinTheFirstSecond_RaisesNothing()
    {
        _timer.Step(0.5);
        _timer.Step(0.25);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_timer.Seconds, Is.Zero);
            Assert.That(_changes, Is.Empty);
        }
    }

    [Test]
    public void Step_WholeSecondReached_RaisesRunTimeChanged()
    {
        _timer.Step(0.5);
        _timer.Step(0.5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_timer.Seconds, Is.EqualTo(1));
            Assert.That(_changes, Is.EqualTo(new[] { 1 }));
        }
    }

    [Test]
    public void Step_FramesOfASixtiethOfASecond_RaisesEachSecondOnItsFrame()
    {
        var frame = 0;
        var raisedOnFrames = new List<int>();
        _events.RunTimeChanged += _ => raisedOnFrames.Add(frame);

        for (frame = 1; frame <= 180; frame++)
        {
            _timer.Step(1.0 / 60);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(raisedOnFrames, Is.EqualTo(new[] { 60, 120, 180 }));
            Assert.That(_changes, Is.EqualTo(new[] { 1, 2, 3 }));
        }
    }

    [Test]
    public void Step_FrameLongerThanASecond_RaisesTheNewSecondOnce()
    {
        _timer.Step(2.5);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_timer.Seconds, Is.EqualTo(2));
            Assert.That(_changes, Is.EqualTo(new[] { 2 }));
        }
    }

    [Test]
    public void Step_NegativeDelta_Throws()
    {
        Assert.That(() => _timer.Step(-0.1), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [TestCase(0, "0:00")]
    [TestCase(9, "0:09")]
    [TestCase(65, "1:05")]
    [TestCase(600, "10:00")]
    [TestCase(3661, "61:01")]
    public void Format_Seconds_ShowsMinutesAndTwoDigitSeconds(int seconds, string expected)
    {
        var text = RunTimer.Format(seconds);

        Assert.That(text, Is.EqualTo(expected));
    }

    [Test]
    public void Format_NegativeSeconds_Throws()
    {
        Assert.That(() => RunTimer.Format(-1), Throws.TypeOf<ArgumentOutOfRangeException>());
    }
}
