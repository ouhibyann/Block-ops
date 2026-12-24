using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Enemies;

/// <summary>
/// Mind of a Rifleman, the basic foot soldier. On patrol, it walks to and fro around its post, turning back at the ends
/// of its patrol and at walls, or stands guard without a patrol range. It spots the player within
/// <see cref="RiflemanTuning.SightRange"/>, ahead or behind: it stops, turns to him and shows the alert for
/// <see cref="RiflemanTuning.AlertTime"/>, unless he gets out of sight meanwhile. It then aims for
/// <see cref="RiflemanTuning.AimTime"/>, its facing locked, and fires one shot straight ahead. Off the screen, it waits.
/// <para>
/// Once it has fired, or from the start when it is sent <see cref="Attack">at the player</see>, it leaves its post for
/// the assault, off the screen too: it runs at the player, hops over what blocks its way and stops short of a pit, until
/// it is near enough, with elbow room. After <see cref="RiflemanTuning.AssaultTime"/>, once on the screen with him in
/// sight, it stops to aim and fire again. It comes nearer after each shot: whoever stands still ends up surrounded.
/// </para>
/// </summary>
public sealed class RiflemanBrain
{
    private readonly float _post;
    private readonly float _patrolRange;
    private float _standOff;
    private float _timeLeft;

    /// <summary>
    /// Brain of a Rifleman posted at <paramref name="post"/>, along x, and facing <paramref name="facing"/>. It patrols
    /// <paramref name="patrolRange"/> pixels to each side of its post, or stands guard there with a range of 0. Its
    /// assault first brings it <paramref name="standOff"/> pixels from the player.
    /// </summary>
    public RiflemanBrain(float post, float patrolRange, float standOff, Facing facing)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(patrolRange);
        _post = post;
        _patrolRange = patrolRange;
        _standOff = standOff;
        Facing = facing;
    }

    public RiflemanPhase Phase { get; private set; }

    public Facing Facing { get; private set; }

    /// <summary>The Rifleman runs at the player from now on, wherever he is, without having to spot him.</summary>
    public void Attack() => Enter(RiflemanPhase.Assault, RiflemanTuning.AssaultTime);

    /// <summary>Decides what the Rifleman does during a physics frame of <paramref name="delta"/> seconds.</summary>
    public RiflemanOrders Step(RiflemanSenses senses, float delta)
    {
        if (!senses.OnScreen && Phase is RiflemanPhase.Aim or RiflemanPhase.Cooldown)
        {
            // The screen left it behind: it comes after the player.
            Attack();
        }

        if (Phase == RiflemanPhase.Dead || (!senses.OnScreen && Phase != RiflemanPhase.Assault))
        {
            return default;
        }

        float? playerX = senses.PlayerX is { } x && Math.Abs(x - senses.X) <= RiflemanTuning.SightRange ? x : null;
        return Phase switch
        {
            RiflemanPhase.Patrol => Patrol(senses, playerX),
            RiflemanPhase.Alert => Alert(senses, playerX, delta),
            RiflemanPhase.Aim => Aim(delta),
            RiflemanPhase.Cooldown => Cooldown(delta),
            _ => Assault(senses, delta),
        };
    }

    /// <summary>The Rifleman is killed: it does nothing more.</summary>
    public void Die() => Phase = RiflemanPhase.Dead;

    private RiflemanOrders Assault(RiflemanSenses senses, float delta)
    {
        var ready = CountDown(delta);
        if (senses.PlayerX is not { } x)
        {
            return default;
        }

        var offset = x - senses.X;
        var distance = Math.Abs(offset);
        Face(offset);
        // Against a wall, it hops over rather than shoot at it.
        if (ready && senses.OnScreen && senses.OnFloor && !senses.Blocked && distance <= RiflemanTuning.SightRange)
        {
            Enter(RiflemanPhase.Aim, RiflemanTuning.AimTime);
            return default;
        }

        // Off the screen, it comes in however near the player is. In the air, it goes on: it never gives up on a hop.
        var hasRoom = !senses.Crowded || distance <= RiflemanTuning.MinStandOff;
        var isNear = senses.OnScreen && distance <= _standOff && hasRoom && !senses.Blocked;
        if (senses.OnFloor && (isNear || senses.PitAhead))
        {
            return default;
        }

        return new RiflemanOrders
        {
            VelocityX = Math.Sign(offset) * RiflemanTuning.AssaultSpeed,
            Hops = senses.Blocked && senses.OnFloor,
        };
    }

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
        if (atEnd || senses.Blocked || senses.PitAhead)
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

        _standOff = Math.Max(_standOff - RiflemanTuning.PressOn, RiflemanTuning.MinStandOff);
        Enter(RiflemanPhase.Cooldown, RiflemanTuning.CooldownTime);
        return new RiflemanOrders { Fires = true };
    }

    private RiflemanOrders Cooldown(float delta)
    {
        if (CountDown(delta))
        {
            Attack();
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
