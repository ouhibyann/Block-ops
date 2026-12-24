using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Combat;

public class PlayerLifeTests
{
    private const float Frame = 1f / 60;

    private static readonly int DeathFrames = Frames(LifeTuning.DeathTime);
    private static readonly int InvulnerableFrames = Frames(LifeTuning.InvulnerableTime);

    private GameEvents _events = null!;
    private GrenadeSupply _grenades = null!;
    private PlayerLife _life = null!;
    private List<string> _raised = null!;

    [SetUp]
    public void CreateLife()
    {
        _events = new GameEvents();
        _grenades = new GrenadeSupply(_events);
        _life = new PlayerLife(_events, _grenades);
        _raised = [];
        _events.PlayerDied += () => _raised.Add("died");
        _events.LivesChanged += lives => _raised.Add($"lives {lives}");
        _events.GameOver += () => _raised.Add("game over");
    }

    [Test]
    public void TakeHit_Alive_KillsAndTakesALife()
    {
        var outcome = _life.TakeHit();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Killed));
            Assert.That(_life.IsDead, Is.True);
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart - 1));
            Assert.That(_raised, Is.EqualTo(new[] { "died", $"lives {LifeTuning.LivesAtStart - 1}" }));
        }
    }

    [Test]
    public void GainLife_AgainAndAgain_AddsLivesUpToTheMaximum()
    {
        var gains = Enumerable.Range(0, LifeTuning.MaxLives).Select(_ => _life.GainLife()).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.MaxLives));
            Assert.That(gains.Count(gained => gained), Is.EqualTo(LifeTuning.MaxLives - LifeTuning.LivesAtStart));
            Assert.That(_raised, Has.Count.EqualTo(LifeTuning.MaxLives - LifeTuning.LivesAtStart));
        }
    }

    [Test]
    public void TakeHit_WhileDead_IsIgnored()
    {
        _life.TakeHit();
        _raised.Clear();

        var outcome = _life.TakeHit();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Ignored));
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart - 1));
            Assert.That(_raised, Is.Empty);
        }
    }

    [Test]
    public void Step_AfterAKillingHit_RespawnsOnTheSpotOnTheFrameThatEndsTheDeathTime()
    {
        _life.TakeHit();

        var (frames, respawn) = StepUntilRespawn();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(frames, Is.EqualTo(DeathFrames));
            Assert.That(respawn, Is.EqualTo(Respawn.OnTheSpot));
            Assert.That(_life.IsDead, Is.False);
            Assert.That(_life.IsInvulnerable, Is.True);
        }
    }

    [Test]
    public void Step_AfterAFall_RespawnsAtTheCheckpoint()
    {
        var outcome = _life.Fall();

        var (_, respawn) = StepUntilRespawn();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Killed));
            Assert.That(respawn, Is.EqualTo(Respawn.AtCheckpoint));
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart - 1));
        }
    }

    [Test]
    public void Step_Respawning_TopsUpTheGrenades()
    {
        _grenades.Take();
        _grenades.Take();
        _life.TakeHit();

        StepUntilRespawn();

        Assert.That(_grenades.Count, Is.EqualTo(WeaponTuning.GrenadesAtStart));
    }

    [Test]
    public void TakeHit_WhileInvulnerable_IsIgnored()
    {
        DieAndRespawn();

        var outcome = _life.TakeHit();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Ignored));
            Assert.That(_life.IsDead, Is.False);
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart - 1));
        }
    }

    [Test]
    public void Step_AfterARespawn_EndsTheInvulnerabilityOnTheFrameThatEndsTheInvulnerableTime()
    {
        DieAndRespawn();

        var frames = 0;
        while (_life.IsInvulnerable && frames < 2 * InvulnerableFrames)
        {
            _life.Step(Frame);
            frames++;
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(frames, Is.EqualTo(InvulnerableFrames));
            Assert.That(_life.TakeHit(), Is.EqualTo(HitOutcome.Killed));
        }
    }

    [Test]
    public void Fall_WhileInvulnerable_Kills()
    {
        DieAndRespawn();

        var outcome = _life.Fall();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Killed));
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart - 2));
        }
    }

    [Test]
    public void BlinksOff_AfterARespawn_HidesEveryOtherBlinkIntervalUntilVulnerable()
    {
        DieAndRespawn();
        var blinkFrames = Frames(LifeTuning.BlinkInterval);
        var blinks = new List<bool>();

        // Samples the middle of the first four blink intervals, away from their edges.
        StepFrames(blinkFrames / 2);
        for (var i = 0; i < 4; i++)
        {
            blinks.Add(_life.BlinksOff);
            StepFrames(blinkFrames);
        }

        StepFrames(InvulnerableFrames);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(blinks, Is.EqualTo(new[] { false, true, false, true }));
            Assert.That(_life.BlinksOff, Is.False);
        }
    }

    [Test]
    public void Step_AfterTheLastLifeIsLost_RaisesGameOverOnceInsteadOfRespawning()
    {
        for (var life = 1; life < LifeTuning.LivesAtStart; life++)
        {
            _life.TakeHit();
            StepUntilRespawn();
            StepFrames(InvulnerableFrames);
        }

        _life.TakeHit();
        _raised.Clear();
        var respawns = new List<Respawn>();
        for (var frame = 0; frame < 3 * DeathFrames; frame++)
        {
            respawns.Add(_life.Step(Frame));
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_life.Lives, Is.Zero);
            Assert.That(_life.IsGameOver, Is.True);
            Assert.That(_life.IsDead, Is.True);
            Assert.That(_raised, Is.EqualTo(new[] { "game over" }));
            Assert.That(respawns, Is.All.EqualTo(Respawn.None));
        }
    }

    [Test]
    public void TakeHit_InGodMode_IsIgnored()
    {
        _life.GodMode = true;

        var outcome = _life.TakeHit();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Ignored));
            Assert.That(_life.IsDead, Is.False);
            Assert.That(_life.CanBeHit, Is.False);
            Assert.That(_raised, Is.Empty);
        }
    }

    [Test]
    public void Fall_InGodMode_Kills()
    {
        _life.GodMode = true;

        var outcome = _life.Fall();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(HitOutcome.Killed));
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart - 1));
        }
    }

    [Test]
    public void SetLives_AnotherNumber_SetsThemAndRaisesLivesChanged()
    {
        _life.SetLives(7);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_life.Lives, Is.EqualTo(7));
            Assert.That(_raised, Is.EqualTo(new[] { "lives 7" }));
        }
    }

    [Test]
    public void SetLives_TheSameNumber_RaisesNothing()
    {
        _life.SetLives(LifeTuning.LivesAtStart);

        Assert.That(_raised, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void SetLives_BelowOne_ThrowsArgumentOutOfRange(int lives)
    {
        Assert.That(() => _life.SetLives(lives), Throws.TypeOf<ArgumentOutOfRangeException>());
    }

    [Test]
    public void SetLives_AfterTheLastLifeIsLostBeforeTheGameIsOver_RespawnsThePlayer()
    {
        _life.SetLives(1);
        _life.TakeHit();

        _life.SetLives(2);
        var (_, respawn) = StepUntilRespawn();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(respawn, Is.EqualTo(Respawn.OnTheSpot));
            Assert.That(_life.IsGameOver, Is.False);
            Assert.That(_life.Lives, Is.EqualTo(2));
        }
    }

    [Test]
    public void SetLives_OnceTheGameIsOver_ThrowsInvalidOperation()
    {
        _life.SetLives(1);
        _life.TakeHit();
        StepFrames(2 * DeathFrames);

        Assert.That(() => _life.SetLives(3), Throws.InvalidOperationException);
    }

    [Test]
    public void Continue_OnceTheGameIsOver_RespawnsThePlayerWithTheLivesOfTheStart()
    {
        _life.SetLives(1);
        _life.Fall();
        StepFrames(2 * DeathFrames);
        _raised.Clear();

        _life.Continue();
        var (frames, respawn) = StepUntilRespawn();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(frames, Is.EqualTo(1));
            Assert.That(respawn, Is.EqualTo(Respawn.AtCheckpoint));
            Assert.That(_life.IsGameOver, Is.False);
            Assert.That(_life.IsInvulnerable, Is.True);
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart));
            Assert.That(_raised, Is.EqualTo(new[] { $"lives {LifeTuning.LivesAtStart}" }));
        }
    }

    [Test]
    public void Continue_BeforeTheGameIsOver_ThrowsInvalidOperation()
    {
        _life.SetLives(1);
        _life.TakeHit();

        Assert.That(_life.Continue, Throws.InvalidOperationException);
    }

    private static int Frames(float seconds) => (int)MathF.Round(seconds / Frame);

    /// <summary>
    /// Steps the dead player frame by frame, and returns how many frames he takes to respawn, and where, giving up after
    /// twice the death time.
    /// </summary>
    private (int Frames, Respawn Respawn) StepUntilRespawn()
    {
        var frames = 0;
        var respawn = Respawn.None;
        while (respawn == Respawn.None && frames < 2 * DeathFrames)
        {
            respawn = _life.Step(Frame);
            frames++;
        }

        return (frames, respawn);
    }

    /// <summary>Kills the player with a hit, then steps him until he respawns, invulnerable.</summary>
    private void DieAndRespawn()
    {
        _life.TakeHit();
        StepUntilRespawn();
    }

    private void StepFrames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _life.Step(Frame);
        }
    }
}
