using BlockOps.Core.Level;

namespace BlockOps.Core.Tests.Level;

public class GoPromptTests
{
    private const float Frame = 1f / 60;
    private const float ScreenWidth = 384;
    private const float Stop = 1000;

    /// <summary>Where the left edge of the screen is when the GO prompt goes.</summary>
    private const float GoneAt = Stop + (ScreenWidth * CameraTuning.GoScrollFraction);

    private GoPrompt _prompt = null!;

    [SetUp]
    public void ShowPrompt()
    {
        _prompt = new GoPrompt();
        _prompt.Show(Stop, ScreenWidth);
    }

    [Test]
    public void Step_ScreenStillAtTheStop_ShowsThenHidesEveryBlinkIntervalInTurn()
    {
        var blinkFrames = (int)MathF.Round(CameraTuning.GoBlinkInterval / Frame);
        var shows = new List<bool>();

        // Samples the middle of the first four blink intervals, away from their edges.
        StepFrames(blinkFrames / 2, Stop);
        for (var i = 0; i < 4; i++)
        {
            shows.Add(_prompt.IsVisible);
            StepFrames(blinkFrames, Stop);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(shows, Is.EqualTo(new[] { true, false, true, false }));
            Assert.That(_prompt.IsUp, Is.True);
        }
    }

    [TestCase(GoneAt - 1, true)]
    [TestCase(GoneAt, false)]
    public void Step_ScreenMovingOn_TakesThePromptDownOnceFarEnough(float left, bool up)
    {
        _prompt.Step(left, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_prompt.IsUp, Is.EqualTo(up));
            Assert.That(_prompt.IsVisible, Is.EqualTo(up));
        }
    }

    [Test]
    public void Show_AtTheNextLockZone_StartsTheBlinkAndTheDistanceAnew()
    {
        StepFrames((int)MathF.Round(1.5f * CameraTuning.GoBlinkInterval / Frame), Stop);
        var nextStop = Stop + ScreenWidth;

        _prompt.Show(nextStop, ScreenWidth);
        _prompt.Step(GoneAt, Frame);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_prompt.IsUp, Is.True);
            Assert.That(_prompt.IsVisible, Is.True);
        }
    }

    private void StepFrames(int count, float left)
    {
        for (var i = 0; i < count; i++)
        {
            _prompt.Step(left, Frame);
        }
    }
}
