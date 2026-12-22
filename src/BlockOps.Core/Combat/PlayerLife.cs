using BlockOps.Core.Events;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Combat;

/// <summary>
/// The player's lives. One hit kills: the player loses a life and lies dead for <see cref="LifeTuning.DeathTime"/>,
/// then respawns with his grenades topped up, invulnerable for <see cref="LifeTuning.InvulnerableTime"/>. Once the
/// last life is lost, the game is over instead, at the end of the death time.
/// </summary>
public sealed class PlayerLife
{
    private readonly GameEvents _events;
    private readonly GrenadeSupply _grenades;
    private float _deathTimeLeft;
    private float _invulnerableTimeLeft;
    private bool _fell;

    public PlayerLife(GameEvents events, GrenadeSupply grenades)
    {
        _events = events;
        _grenades = grenades;
        Lives = LifeTuning.LivesAtStart;
    }

    /// <summary>Lives left, counting the one being played.</summary>
    public int Lives { get; private set; }

    /// <summary>Whether the player is dead: lying dead before a respawn, or for good once the game is over.</summary>
    public bool IsDead { get; private set; }

    /// <summary>Whether the last life is lost and its death time over.</summary>
    public bool IsGameOver { get; private set; }

    /// <summary>Whether the player is alive but invulnerable, after a respawn.</summary>
    public bool IsInvulnerable => !IsDead && _invulnerableTimeLeft > 0;

    /// <summary>Whether an attack would kill the player: alive and not invulnerable.</summary>
    public bool CanBeHit => !IsDead && !IsInvulnerable;

    /// <summary>
    /// Whether the body of the invulnerable player is hidden, as it blinks: it shows for
    /// <see cref="LifeTuning.BlinkInterval"/>, then hides as long, in turn.
    /// </summary>
    public bool BlinksOff =>
        IsInvulnerable && (int)((LifeTuning.InvulnerableTime - _invulnerableTimeLeft) / LifeTuning.BlinkInterval) % 2 == 1;

    /// <summary>
    /// An enemy attack hits the player: it kills him, unless he is dead or invulnerable. A death raises
    /// <see cref="GameEvents.PlayerDied"/> and <see cref="GameEvents.LivesChanged"/>.
    /// </summary>
    public HitOutcome TakeHit() => CanBeHit ? Die(fell: false) : HitOutcome.Ignored;

    /// <summary>The player falls into a pit: it kills him, even invulnerable, unless he is already dead.</summary>
    public HitOutcome Fall() => IsDead ? HitOutcome.Ignored : Die(fell: true);

    /// <summary>
    /// Counts down the death or invulnerable time during a physics frame of <paramref name="delta"/> seconds. At the end
    /// of the death time, the player respawns, or the last life is lost, which raises <see cref="GameEvents.GameOver"/>.
    /// </summary>
    public Respawn Step(float delta)
    {
        if (!IsDead)
        {
            _invulnerableTimeLeft = Timers.CountDown(_invulnerableTimeLeft, delta);
            return Respawn.None;
        }

        if (IsGameOver)
        {
            return Respawn.None;
        }

        _deathTimeLeft = Timers.CountDown(_deathTimeLeft, delta);
        if (_deathTimeLeft > 0)
        {
            return Respawn.None;
        }

        if (Lives == 0)
        {
            IsGameOver = true;
            _events.RaiseGameOver();
            return Respawn.None;
        }

        IsDead = false;
        _invulnerableTimeLeft = LifeTuning.InvulnerableTime;
        _grenades.Refill();
        return _fell ? Respawn.AtCheckpoint : Respawn.OnTheSpot;
    }

    private HitOutcome Die(bool fell)
    {
        IsDead = true;
        _fell = fell;
        _deathTimeLeft = LifeTuning.DeathTime;
        _invulnerableTimeLeft = 0;
        Lives--;
        _events.RaisePlayerDied();
        _events.RaiseLivesChanged(Lives);
        return HitOutcome.Killed;
    }
}
