using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using NSubstitute;

namespace BlockOps.Core.Tests.Simulations;

/// <summary>
/// The player under an enemy's fire, frame by frame, wired as in the game: each enemy shot that reaches the player is a
/// hit on his life, which a death costs, before he respawns with his grenades topped up, invulnerable for a while.
/// Substitutes subscribe to the events, to check which were raised, and in what order.
/// </summary>
public class PlayerDeathSimulationTests
{
    private const float Frame = 1f / 60;

    private GameEvents _events = null!;
    private GrenadeSupply _grenades = null!;
    private PlayerLife _life = null!;
    private Action _died = null!;
    private Action<int> _livesChanged = null!;
    private Action<int> _grenadesChanged = null!;
    private Action _gameOver = null!;

    [SetUp]
    public void WirePlayer()
    {
        _events = new GameEvents();
        _grenades = new GrenadeSupply(_events);
        _life = new PlayerLife(_events, _grenades);
        _died = Substitute.For<Action>();
        _livesChanged = Substitute.For<Action<int>>();
        _grenadesChanged = Substitute.For<Action<int>>();
        _gameOver = Substitute.For<Action>();
    }

    [Test]
    public void EnemyShots_OneKillsThenTheNextReachesTheRespawnedPlayer_OnlyTheFirstCostsALife()
    {
        // The player threw 3 grenades. Shots reach him every 1.5 s: the second, while he is invulnerable.
        _grenades.Take();
        _grenades.Take();
        _grenades.Take();
        Subscribe();

        Play(frames: 200, shotInterval: 1.5f);

        Received.InOrder(() =>
        {
            _died();
            _livesChanged(LifeTuning.LivesAtStart - 1);
            _grenadesChanged(WeaponTuning.GrenadesAtStart);
        });
        _gameOver.DidNotReceive()();
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_life.IsDead, Is.False);
            Assert.That(_life.Lives, Is.EqualTo(LifeTuning.LivesAtStart - 1));
        }
    }

    [Test]
    public void EnemyShots_EachReachingAVulnerablePlayer_RaiseGameOverOnceTheLastLifeIsLost()
    {
        Subscribe();

        // Shots 4 s apart: each reaches the player once he is vulnerable again.
        Play(frames: 900, shotInterval: 4f);

        Received.InOrder(() =>
        {
            _died();
            _livesChanged(2);
            _died();
            _livesChanged(1);
            _died();
            _livesChanged(0);
            _gameOver();
        });
        Assert.That(_life.IsGameOver, Is.True);
    }

    private void Subscribe()
    {
        _events.PlayerDied += _died;
        _events.LivesChanged += _livesChanged;
        _events.GrenadesChanged += _grenadesChanged;
        _events.GameOver += _gameOver;
    }

    /// <summary>
    /// Plays <paramref name="frames"/> physics frames. The first enemy shot reaches the player after 0.5 s, then one
    /// every <paramref name="shotInterval"/> seconds.
    /// </summary>
    private void Play(int frames, float shotInterval)
    {
        var firstShotFrame = (int)MathF.Round(0.5f / Frame);
        var shotIntervalFrames = (int)MathF.Round(shotInterval / Frame);
        for (var frame = 0; frame < frames; frame++)
        {
            if (frame >= firstShotFrame && (frame - firstShotFrame) % shotIntervalFrames == 0)
            {
                _life.TakeHit();
            }

            _life.Step(Frame);
        }
    }
}
