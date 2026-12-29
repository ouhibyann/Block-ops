using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Vehicles;

public enum TankPhase
{
    Parked,
    Driving,
    Launched,
    Destroyed,
}

public readonly record struct TankStatus(int Armour, int Shells);

public readonly record struct TankInput
{
    public float MoveX { get; init; }
    public float AimY { get; init; }
    public bool Jump { get; init; }
    public bool Shoot { get; init; }
    public bool Cannon { get; init; }
    public bool Eject { get; init; }
}

public readonly record struct TankOrders(float Speed, bool Jumps = false, bool Shoots = false, bool FiresShell = false);

/// <summary>
/// The mini-tank. The driver keeps his weapon and grenades. Special sends the empty vehicle rolling on its own,
/// while losing the last point of armour destroys it on the spot. Both ways eject the driver unharmed.
/// </summary>
public sealed class TankDrive(GameEvents events)
{
    public const int FullArmour = 3;
    public const int StartingShells = 12;
    public const float Speed = 108;
    public const float JumpSpeed = 390;
    public const float LaunchSpeed = 210;
    public const float LaunchTime = 0.85f;
    public const float ShellInterval = 0.6f;
    public const float ShellSpeed = 260;
    private const float SwivelTime = 0.25f;
    private const float RecoilTime = 0.2f;
    private const float RecoilSpeed = 140;

    private PlayerLife? _driver;
    private float _gunWait;
    private float _cannonWait;
    private float _rollTime;
    private float _recoilLeft;
    private int _away;

    public int Armour { get; private set; } = FullArmour;

    public int Shells { get; private set; } = StartingShells;

    public TankPhase Phase { get; private set; }

    /// <summary>An empty tank deflected by armour breaks up without damaging the enemy that stopped it.</summary>
    public bool Deflected { get; private set; }

    public TankStatus? Status => Phase == TankPhase.Driving ? new TankStatus(Armour, Shells) : null;

    public Facing Facing { get; private set; }

    /// <summary>Degrees above the horizontal, relative to the way the tank faces.</summary>
    public float GunAngle { get; private set; }

    private int Ahead => Facing == Facing.Right ? 1 : -1;

    public bool Enter(PlayerLife driver)
    {
        if (Phase != TankPhase.Parked || !driver.Board())
        {
            return false;
        }

        _driver = driver;
        Phase = TankPhase.Driving;
        events.RaiseTankChanged(Status);
        return true;
    }

    internal void CreditRoadkill() => events.RaiseRoadkill();

    /// <summary>Push away from the impact. A launched hull rolls back the way it came.</summary>
    internal void Bounce(float offsetX)
    {
        _away = offsetX == 0 ? -Ahead : -Math.Sign(offsetX);
        _recoilLeft = RecoilTime;
        if (Phase == TankPhase.Launched)
        {
            Deflect();
        }

        LosePlate();
    }

    private void Deflect()
    {
        Deflected = true;
        Facing = _away < 0 ? Facing.Left : Facing.Right;
    }

    /// <summary>One hit on the hull costs one plate, regardless of the weapon.</summary>
    public void TakeHit()
    {
        if (Phase == TankPhase.Driving)
        {
            LosePlate();
        }
    }

    private void LosePlate()
    {
        Armour--;
        if (Armour == 0)
        {
            Destroy();
        }
        else if (Phase == TankPhase.Driving)
        {
            events.RaiseTankChanged(Status);
        }
    }

    /// <summary>Drives, swivels the gun and fires both weapons on independent timers.</summary>
    public TankOrders Step(TankInput input, bool onFloor, float delta)
    {
        if (Phase == TankPhase.Driving && input.Eject)
        {
            // Contacts are resolved before input. Ejecting on the same frame must not cancel a bounce.
            if (_recoilLeft > 0)
            {
                Deflect();
            }

            _rollTime = LaunchTime;
            Leave(TankPhase.Launched);
        }

        if (Phase == TankPhase.Launched)
        {
            _rollTime = Timers.CountDown(_rollTime, delta);
            if (_rollTime > 0)
            {
                return new TankOrders(Ahead * LaunchSpeed);
            }

            Destroy();
        }

        if (Phase != TankPhase.Driving)
        {
            return default;
        }

        var motion = Math.Sign(input.MoveX);
        Facing = motion switch { < 0 => Facing.Left, > 0 => Facing.Right, _ => Facing };
        var aim = input.AimY switch { < 0 => Aim.Up, > 0 => Aim.Down, _ => Aim.Forward };
        GunAngle = Aiming.Sweep(GunAngle, aim, SwivelTime, delta);
        _gunWait = Timers.CountDown(_gunWait, delta);
        _cannonWait = Timers.CountDown(_cannonWait, delta);

        var shoot = input.Shoot && _gunWait == 0;
        var fireShell = input.Cannon && Shells > 0 && _cannonWait == 0;
        if (shoot)
        {
            _gunWait = WeaponTuning.HeavyMachineGun.FireInterval;
        }

        if (fireShell)
        {
            _cannonWait = ShellInterval;
            Shells--;
            events.RaiseTankChanged(Status);
        }

        var speed = _recoilLeft > 0 ? _away * RecoilSpeed : motion * Speed;
        _recoilLeft = Timers.CountDown(_recoilLeft, delta);
        return new TankOrders(speed, input.Jump && onFloor, shoot, fireShell);
    }

    public void Destroy() => Leave(TankPhase.Destroyed);

    private void Leave(TankPhase next)
    {
        Phase = next;
        if (_driver is not null)
        {
            _driver.Eject();
            _driver = null;
            events.RaiseTankChanged(null);
        }
    }
}
