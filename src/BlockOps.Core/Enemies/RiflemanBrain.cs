using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Enemies;

/// <summary>
/// Mind of a Rifleman, the basic foot soldier. On patrol, it walks to and fro around its post, turning back at the ends
/// of its patrol and at walls, or stands guard without a patrol range. It spots the player within
/// <see cref="RiflemanTuning.SightRange"/>, ahead or behind: it stops, turns to him and shows the alert for
/// <see cref="RiflemanTuning.AlertTime"/>, unless he gets out of sight meanwhile. It then aims for
/// <see cref="RiflemanTuning.AimTime"/>, its facing locked, and fires one shot straight ahead. After
/// <see cref="RiflemanTuning.CooldownTime"/>, turned to the player, it aims again if he is still in sight, or goes back
/// to its patrol. Off the screen, it waits.
/// </summary>
public sealed class RiflemanBrain
{
    private readonly float _post;
    private readonly float _patrolRange;
    private float _timeLeft;

    /// <summary>
    /// Brain of a Rifleman posted at <paramref name="post"/>, along x, and facing <paramref name="facing"/>. It patrols
    /// <paramref name="patrolRange"/> pixels to each side of its post, or stands guard there with a range of 0.
    /// </summary>
    public RiflemanBrain(float post, float patrolRange, Facing facing)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(patrolRange);
        _post = post;
        _patrolRange = patrolRange;
        Facing = facing;
    }

    public RiflemanPhase Phase { get; private set; }

    public Facing Facing { get; private set; }

    /// <summary>Decides what the Rifleman does during a physics frame of <paramref name="delta"/> seconds.</summary>
    public RiflemanOrders Step(RiflemanSenses senses, float delta)
    {
        if (Phase == RiflemanPhase.Dead || !senses.OnScreen)
        {
            return default;
        }

        float? playerX = senses.PlayerX is { } x && Math.Abs(x - senses.X) <= RiflemanTuning.SightRange ? x : null;
        return Phase switch
        {
            RiflemanPhase.Patrol => Patrol(senses, playerX),
            RiflemanPhase.Alert => Alert(senses, playerX, delta),
            RiflemanPhase.Aim => Aim(delta),
            _ => Cooldown(senses, playerX, delta),
        };
    }

    /// <summary>The Rifleman is killed: it does nothing more.</summary>
    public void Die() => Phase = RiflemanPhase.Dead;

    private RiflemanOrders Patrol(RiflemanSenses senses, float? playerX)
    {
        if (playerX is { } x)
        {
            Face(x - senses.X);
            Enter(RiflemanPhase.Alert, RiflemanTuning.AlertTime);
            return new RiflemanOrders { Spots = true };
        }

        if (_patrolRange == 0)
        {
            return default;
        }

        var offset = senses.X - _post;
        var atEnd = Facing == Facing.Right ? offset >= _patrolRange : offset <= -_patrolRange;
        if (atEnd || senses.Blocked)
        {
            Facing = Facing == Facing.Right ? Facing.Left : Facing.Right;
        }

        return new RiflemanOrders { VelocityX = (Facing == Facing.Right ? 1 : -1) * RiflemanTuning.PatrolSpeed };
    }

    private RiflemanOrders Alert(RiflemanSenses senses, float? playerX, float delta)
    {
        if (playerX is not { } x)
        {
            Phase = RiflemanPhase.Patrol;
            return default;
        }

        Face(x - senses.X);
        if (CountDown(delta))
        {
            Enter(RiflemanPhase.Aim, RiflemanTuning.AimTime);
        }

        return default;
    }

    private RiflemanOrders Aim(float delta)
    {
        if (!CountDown(delta))
        {
            return default;
        }

        Enter(RiflemanPhase.Cooldown, RiflemanTuning.CooldownTime);
        return new RiflemanOrders { Fires = true };
    }

    private RiflemanOrders Cooldown(RiflemanSenses senses, float? playerX, float delta)
    {
        if (playerX is { } x)
        {
            Face(x - senses.X);
        }

        if (!CountDown(delta))
        {
            return default;
        }

        if (playerX is null)
        {
            Phase = RiflemanPhase.Patrol;
        }
        else
        {
            Enter(RiflemanPhase.Aim, RiflemanTuning.AimTime);
        }

        return default;
    }

    private void Enter(RiflemanPhase phase, float time)
    {
        Phase = phase;
        _timeLeft = time;
    }

    /// <summary>Counts the time of the phase down by <paramref name="delta"/>, and returns whether it is over.</summary>
    private bool CountDown(float delta)
    {
        _timeLeft = Timers.CountDown(_timeLeft, delta);
        return _timeLeft == 0;
    }

    /// <summary>Turns to the player, <paramref name="offset"/> pixels away along x: ahead or behind.</summary>
    private void Face(float offset) => Facing = offset switch
    {
        > 0 => Facing.Right,
        < 0 => Facing.Left,
        _ => Facing,
    };
}
