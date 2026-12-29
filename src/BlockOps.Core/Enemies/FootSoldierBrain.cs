using System.Numerics;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Enemies;

/// <summary>
/// Mind of an enemy on foot, whose <see cref="FootSoldierTuning"/> sets its kind. On patrol, it walks to and fro around
/// its post, turning back at the ends of its patrol and at walls, or stands guard without a patrol range. It spots the
/// player within <see cref="FootSoldierTuning.SightRange"/>, ahead or behind: it stops, turns to him and shows the alert
/// for <see cref="FootSoldierTuning.AlertTime"/>, unless he gets out of sight meanwhile. With him in range, it then aims
/// for <see cref="FootSoldierTuning.AimTime"/>, its facing locked, and attacks once, straight ahead. Off the screen, it
/// waits.
/// <para>
/// Once it has attacked, or if he is out of range, or from the start when it is sent <see cref="Attack">at the
/// player</see>, it leaves its post for the assault, off the screen too: it runs at the player, hops over what blocks
/// its way and stops short of a pit, or leaps over it, until it is near enough, with elbow room and nothing in between:
/// it comes over his cover, and down to him from a platform. After <see cref="FootSoldierTuning.AssaultTime"/>, once on
/// the screen with him in range, it stops to aim and attack again. It comes nearer after each attack: whoever stands
/// still ends up surrounded.
/// </para>
/// </summary>
public sealed class FootSoldierBrain
{
    /// <summary>How near the player is along x when he counts as right above it or below it: it does not turn.</summary>
    private const float Underfoot = 4f;

    /// <summary>How far above or below it the player must be for it to go up or down to him: any less is a step.</summary>
    private const float StoreyFrom = 24f;

    /// <summary>How near the player must be along x for it to leap up to him, or to drop down to him.</summary>
    private const float StoreyWithin = 48f;

    private readonly FootSoldierTuning _tuning;
    private readonly float _post;
    private readonly float _patrolRange;
    private float _standOff;
    private float _timeLeft;
    private float _turnTimeLeft;

    /// <summary>
    /// Brain of an enemy of the kind that <paramref name="tuning"/> sets, posted at <paramref name="post"/>, along x, and
    /// facing <paramref name="facing"/>. It patrols <paramref name="patrolRange"/> pixels to each side of its post, or
    /// stands guard there with a range of 0. Its assault first brings it <paramref name="standOff"/> pixels from the
    /// player.
    /// </summary>
    public FootSoldierBrain(FootSoldierTuning tuning, float post, float patrolRange, float standOff, Facing facing)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(patrolRange);
        _tuning = tuning;
        _post = post;
        _patrolRange = patrolRange;
        _standOff = standOff;
        _turnTimeLeft = tuning.TurnTime;
        Facing = facing;
    }

    public FootSoldierPhase Phase { get; private set; }

    public Facing Facing { get; private set; }

    private int Ahead => Facing == Facing.Right ? 1 : -1;

    /// <summary>It runs at the player from now on, wherever he is, without having to spot him.</summary>
    public void Attack() => Enter(FootSoldierPhase.Assault, _tuning.AssaultTime);

    /// <summary>It comes down under a parachute, helpless, then runs at the player once it lands.</summary>
    public void Drop() => Phase = FootSoldierPhase.Descent;

    /// <summary>Decides what it does during a physics frame of <paramref name="delta"/> seconds.</summary>
    public FootSoldierOrders Step(FootSoldierSenses senses, float delta)
    {
        if (Phase == FootSoldierPhase.Descent && senses.OnFloor)
        {
            Attack();
        }

        if (!senses.OnScreen && Phase is FootSoldierPhase.Aim or FootSoldierPhase.Cooldown)
        {
            // The screen left it behind: it comes after the player.
            Attack();
        }

        if (Phase is FootSoldierPhase.Dead or FootSoldierPhase.Descent
            || (!senses.OnScreen && Phase != FootSoldierPhase.Assault))
        {
            return default;
        }

        Vector2? player = senses.Player is { } feet
            && Math.Abs(feet.X - senses.Feet.X) <= FootSoldierTuning.SightRange ? feet : null;
        return Phase switch
        {
            FootSoldierPhase.Patrol => Patrol(senses, player, delta),
            FootSoldierPhase.Alert => Alert(senses, player, delta),
            FootSoldierPhase.Aim => Aim(delta),
            FootSoldierPhase.Cooldown => Cooldown(senses, delta),
            _ => Assault(senses, delta),
        };
    }

    /// <summary>It is killed: it does nothing more.</summary>
    public void Die() => Phase = FootSoldierPhase.Dead;

    private FootSoldierOrders Assault(FootSoldierSenses senses, float delta)
    {
        var ready = CountDown(delta);
        if (senses.Player is not { } player)
        {
            return default;
        }

        var offset = player - senses.Feet;
        var distance = Math.Abs(offset.X);
        if (distance > Underfoot && !Face(offset.X, delta) && senses.OnFloor)
        {
            return default;
        }

        // Against a wall, it hops over rather than attack it.
        if (ready && senses.OnScreen && senses.OnFloor && !senses.Blocked && CanReach(senses, offset))
        {
            Enter(FootSoldierPhase.Aim, _tuning.AimTime);
            return default;
        }

        var changesStorey = senses.OnFloor && senses.PlayerOnFloor && distance <= StoreyWithin;
        var leaps = _tuning.Leaps && ((senses.OnFloor && senses.PitAhead) || (changesStorey && offset.Y < -StoreyFrom));
        var isBelow = offset.Y > StoreyFrom;
        // Off the screen, it comes in however near the player is. In the air, it goes on: it never gives up on a hop.
        var hasRoom = !senses.Crowded || distance <= _tuning.MinStandOff;
        var isNear = senses.OnScreen && distance <= _standOff && hasRoom
            && !senses.Blocked && (_tuning.Lobs || (!senses.Covered && !isBelow));
        if (senses.OnFloor && !leaps && (isNear || senses.PitAhead))
        {
            return default;
        }

        return new FootSoldierOrders
        {
            // With him right below, it runs on, off its ledge.
            VelocityX = distance > Underfoot || isBelow ? Ahead * _tuning.AssaultSpeed : 0,
            Hops = senses.OnFloor && (senses.Blocked || leaps),
            Drops = changesStorey && isBelow,
        };
    }

    private FootSoldierOrders Patrol(FootSoldierSenses senses, Vector2? player, float delta)
    {
        if (player is { } feet)
        {
            Face(feet.X - senses.Feet.X, delta);
            Enter(FootSoldierPhase.Alert, FootSoldierTuning.AlertTime);
            return new FootSoldierOrders { Spots = true };
        }

        if (_patrolRange == 0)
        {
            return default;
        }

        var offset = senses.Feet.X - _post;
        var atEnd = Facing == Facing.Right ? offset >= _patrolRange : offset <= -_patrolRange;
        if (atEnd || senses.Blocked || senses.PitAhead)
        {
            Facing = Facing == Facing.Right ? Facing.Left : Facing.Right;
        }

        return new FootSoldierOrders { VelocityX = Ahead * FootSoldierTuning.PatrolSpeed };
    }

    private FootSoldierOrders Alert(FootSoldierSenses senses, Vector2? player, float delta)
    {
        if (player is not { } feet)
        {
            Phase = FootSoldierPhase.Patrol;
            return default;
        }

        var offset = feet - senses.Feet;
        var faces = Face(offset.X, delta);
        if (CountDown(delta) && faces)
        {
            if (CanReach(senses, offset))
            {
                Enter(FootSoldierPhase.Aim, _tuning.AimTime);
            }
            else
            {
                Attack();
            }
        }

        return default;
    }

    private FootSoldierOrders Aim(float delta)
    {
        if (!CountDown(delta))
        {
            return default;
        }

        _standOff = Math.Max(_standOff - _tuning.PressOn, _tuning.MinStandOff);
        Enter(FootSoldierPhase.Cooldown, _tuning.CooldownTime);
        return new FootSoldierOrders { Attacks = true, VelocityX = Ahead * _tuning.LungeSpeed };
    }

    private FootSoldierOrders Cooldown(FootSoldierSenses senses, float delta)
    {
        var lunges = _timeLeft > _tuning.CooldownTime - _tuning.LungeTime && !senses.PitAhead;
        if (CountDown(delta))
        {
            Attack();
        }

        return lunges ? new FootSoldierOrders { VelocityX = Ahead * _tuning.LungeSpeed } : default;
    }

    /// <summary>
    /// Whether its attack can reach the player, <paramref name="offset"/> away: in range and, unless it lobs over them,
    /// not a storey below, and with no wall in between.
    /// </summary>
    private bool CanReach(FootSoldierSenses senses, Vector2 offset) =>
        Math.Abs(offset.X) <= _tuning.AttackRange
        && (_tuning.Lobs || (!senses.Covered && offset.Y >= -_tuning.AttackHeight && offset.Y <= StoreyFrom));

    private void Enter(FootSoldierPhase phase, float time)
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

    /// <summary>
    /// Turns to the player, <paramref name="offset"/> pixels away along x, once he has been behind it for
    /// <see cref="FootSoldierTuning.TurnTime"/>, and returns whether it faces him.
    /// </summary>
    private bool Face(float offset, float delta)
    {
        if (offset * Ahead < 0)
        {
            _turnTimeLeft = Timers.CountDown(_turnTimeLeft, delta);
            if (_turnTimeLeft > 0)
            {
                return false;
            }

            Facing = Facing == Facing.Right ? Facing.Left : Facing.Right;
        }

        _turnTimeLeft = _tuning.TurnTime;
        return true;
    }
}
