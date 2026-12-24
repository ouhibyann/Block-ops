using BlockOps.Core.Combat;

namespace BlockOps.Core.Tests.Combat;

public class ContinueOfferTests
{
    private const float Frame = 1f / 60;

    [Test]
    public void Step_OnOffer_CountsTheSecondsDownThenCloses()
    {
        var offer = new ContinueOffer(continues: 1);
        var seconds = new List<int>();
        offer.Open();

        // Samples the middle of each second, away from its edges.
        StepFrames(offer, 30);
        while (offer.IsOpen && seconds.Count < 2 * LifeTuning.ContinueTime)
        {
            seconds.Add(offer.Seconds);
            StepFrames(offer, 60);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(seconds, Is.EqualTo(Enumerable.Range(1, (int)LifeTuning.ContinueTime).Reverse()));
            Assert.That(offer.Seconds, Is.Zero);
            Assert.That(offer.Left, Is.EqualTo(1));
        }
    }

    [Test]
    public void Take_OnOffer_UsesTheContinueUpAndCloses()
    {
        var offer = new ContinueOffer(continues: 3);
        offer.Open();

        offer.Take();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(offer.Left, Is.EqualTo(2));
            Assert.That(offer.IsOpen, Is.False);
        }
    }

    [Test]
    public void Open_OnceTheLastContinueIsTaken_OffersNone()
    {
        var offer = new ContinueOffer(continues: 1);
        offer.Open();
        offer.Take();

        offer.Open();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(offer.IsOpen, Is.False);
            Assert.That(offer.Take, Throws.InvalidOperationException);
        }
    }

    [Test]
    public void Open_WithUnlimitedContinues_StillOffersOneAfterMany()
    {
        var offer = new ContinueOffer(continues: null);
        for (var taken = 0; taken < 2 * LifeTuning.ContinuesAtStart; taken++)
        {
            offer.Open();
            offer.Take();
        }

        offer.Open();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(offer.IsOpen, Is.True);
            Assert.That(offer.Left, Is.Null);
        }
    }

    [TestCase(0)]
    [TestCase(1)]
    public void TakesAnswers_AfterTheGameIsOver_OnlyOnceTheAnswerDelayHasPassed(int continues)
    {
        var offer = new ContinueOffer(continues);
        offer.Open();

        StepFrames(offer, (int)(LifeTuning.AnswerDelay / Frame) - 1);
        var before = offer.TakesAnswers;
        StepFrames(offer, 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before, Is.False);
            Assert.That(offer.TakesAnswers, Is.True);
        }
    }

    private static void StepFrames(ContinueOffer offer, int count)
    {
        for (var i = 0; i < count; i++)
        {
            offer.Step(Frame);
        }
    }
}
