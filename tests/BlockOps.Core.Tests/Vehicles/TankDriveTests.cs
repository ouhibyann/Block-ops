using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Vehicles;
using BlockOps.Core.Weapons;

namespace BlockOps.Core.Tests.Vehicles;

public class TankDriveTests
{
    private readonly GameEvents _events = new();
    private TankDrive _tank = null!;
    private PlayerLife _player = null!;

    [SetUp]
    public void ParkTank()
    {
        _tank = new TankDrive(_events);
        _player = new PlayerLife(_events, new GrenadeSupply(_events));
    }

    [Test]
    public void Enter_WhileDead_CannotBoard()
    {
        _player.TakeHit();

        var boarded = _tank.Enter(_player);

        Assert.That(boarded, Is.False);
        Assert.That(_tank.Phase, Is.EqualTo(TankPhase.Parked));
    }

    [Test]
    public void Enter_SameDriver_CannotDriveTwoTanks()
    {
        _tank.Enter(_player);
        var other = new TankDrive(_events);

        var boarded = other.Enter(_player);

        Assert.That(boarded, Is.False);
        Assert.That(_player.TakeHit(), Is.EqualTo(HitOutcome.Ignored));
    }

    [Test]
    public void TakeHit_ThirdHit_EjectsTheDriverAliveAndProtected()
    {
        var lives = _player.Lives;
        _tank.Enter(_player);
        _tank.TakeHit();
        _tank.TakeHit();
        var lastPlate = _tank.Status;

        _tank.TakeHit();
        _tank.TakeHit();

        Assert.That(lastPlate, Is.EqualTo(new TankStatus(1, TankDrive.StartingShells)));
        Assert.That(_tank.Phase, Is.EqualTo(TankPhase.Destroyed));
        Assert.That(_tank.Armour, Is.Zero);
        Assert.That(_player.InVehicle, Is.False);
        Assert.That(_player.Lives, Is.EqualTo(lives));
        Assert.That(_player.IsInvulnerable, Is.True);
        _player.Step(LifeTuning.InvulnerableTime);
        Assert.That(_player.CanBeHit, Is.True);
    }

    [Test]
    public void Step_Eject_LaunchesInTheLastDirectionThenExplodes()
    {
        _tank.Enter(_player);
        _tank.Step(new TankInput { MoveX = -1 }, true, 0.1f);

        var launch = _tank.Step(new TankInput { Eject = true, Cannon = true }, true, 0.1f);
        var empty = _tank.Phase;
        var boardedAgain = _tank.Enter(_player);
        _tank.Step(default, true, TankDrive.LaunchTime);

        Assert.That(launch.Speed, Is.EqualTo(-TankDrive.LaunchSpeed));
        Assert.That(launch.FiresShell, Is.False);
        Assert.That(empty, Is.EqualTo(TankPhase.Launched));
        Assert.That(boardedAgain, Is.False);
        Assert.That(_tank.Phase, Is.EqualTo(TankPhase.Destroyed));
        Assert.That(_player.IsDead, Is.False);
    }

    [Test]
    public void Step_EmptyCannon_TheMachineGunKeepsFiring()
    {
        _tank.Enter(_player);
        var both = new TankInput { Shoot = true, Cannon = true };
        var shots = 0;

        for (var i = 0; i < TankDrive.StartingShells + 2; i++)
        {
            if (_tank.Step(both, true, TankDrive.ShellInterval).FiresShell)
            {
                shots++;
            }
        }

        Assert.That(shots, Is.EqualTo(12));
        Assert.That(_tank.Shells, Is.Zero);
        Assert.That(_tank.Step(both, true, 0.1f).Shoots, Is.True);
    }

    [Test]
    public void Step_CannonCoolingDown_SwivelsAndFiresTheGunWithoutAnotherShell()
    {
        _tank.Enter(_player);
        var input = new TankInput { AimY = -1, Cannon = true, Shoot = true, Jump = true };
        var first = _tank.Step(input, true, 0.1f);
        var angle = _tank.GunAngle;

        var next = _tank.Step(input, false, 0.1f);

        Assert.That(first.Jumps && first.FiresShell && first.Shoots, Is.True);
        Assert.That(angle, Is.GreaterThan(0).And.LessThan(90));
        Assert.That(_tank.GunAngle, Is.GreaterThan(angle));
        Assert.That(next.Shoots, Is.True);
        Assert.That(next.FiresShell || next.Jumps, Is.False);
        Assert.That(_tank.Shells, Is.EqualTo(TankDrive.StartingShells - 1));
    }
}
