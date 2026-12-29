using BlockOps.Core.Movement;
using BlockOps.Core.Vehicles;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A tank waiting for a driver. It moves before the player, whose body follows it while the hull takes the hits.
/// The rocket launcher and this tank's cannon share their projectile, but a shell flies faster and straight.
/// </summary>
public partial class MiniTank : CharacterBody2D
{
    public const string ScenePath = "res://vehicle/MiniTank.tscn";

    private const float GunLength = 20;
    private const float BarrelLength = 32;
    private const float HalfWidth = 20;

    private Area2D _door = null!;
    private Hurtbox _hull = null!;
    private Node2D _look = null!;
    private AnimatedSprite2D _body = null!;
    private Sprite2D _turret = null!;
    private Marker2D _cannon = null!;
    private BulletPool _bullets = null!;
    private OneShotEffect _flash = null!;
    private OneShotEffect _blast = null!;
    private Explosion _explosion = null!;
    private Player? _driver;
    private bool _sinking;
    private Tween? _hit;

    public TankDrive Drive { get; private set; } = null!;

    public override void _Ready()
    {
        Drive = new TankDrive(Level.EventsOf(this));
        _door = GetNode<Area2D>("%Door");
        _hull = GetNode<Hurtbox>("%Hull");
        _hull.HitTaken += _ => TakeHit();
        _look = GetNode<Node2D>("%Look");
        _body = GetNode<AnimatedSprite2D>("%Body");
        _turret = GetNode<Sprite2D>("%Turret");
        _cannon = GetNode<Marker2D>("%Cannon");
        _flash = GetNode<OneShotEffect>("%Flash");
        _blast = GetNode<OneShotEffect>("%Blast");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(WeaponTuning.HeavyMachineGun.MaxShotsOnScreen);
        _explosion = GetNode<Explosion>("%Explosion");
        _explosion.Finished += QueueFree;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Drive.Phase == TankPhase.Parked && !Board())
        {
            return;
        }

        if (_sinking)
        {
            Burst(launched: false);
            return;
        }

        var input = _driver is null ? default : new TankInput
        {
            MoveX = Input.GetAxis(InputActions.MoveLeft, InputActions.MoveRight),
            AimY = Input.GetAxis(InputActions.MoveUp, InputActions.MoveDown),
            Jump = Input.IsActionJustPressed(InputActions.Jump),
            Shoot = Input.IsActionPressed(InputActions.Shoot),
            Cannon = Input.IsActionPressed(InputActions.Grenade),
            Eject = Input.IsActionJustPressed(InputActions.Special),
        };
        var orders = Drive.Step(input, IsOnFloor(), (float)delta);
        if (Drive.Phase == TankPhase.Destroyed)
        {
            Burst(launched: true);
            return;
        }

        if (Drive.Phase == TankPhase.Launched && _driver is not null)
        {
            Eject();
        }

        Move(orders, (float)delta);
        var screen = this.GetScreenRect();
        if (_driver is not null)
        {
            var x = PlayerMovement.KeepOnScreen(GlobalPosition.X, HalfWidth, screen.Position.X, screen.End.X);
            GlobalPosition = GlobalPosition with { X = x };
        }
        else if (IsOnWall() || !screen.Grow(HalfWidth).HasPoint(GlobalPosition))
        {
            Burst(launched: true);
            return;
        }

        _look.Scale = new Vector2(Drive.Facing == Facing.Left ? -1 : 1, 1);
        _turret.Rotation = -Mathf.DegToRad(Drive.GunAngle);
        _body.ShowAnimation(_driver is null ? "launch" : orders.Speed != 0 ? "roll" : "idle");
        if (orders.Shoots)
        {
            var direction = Aiming.Direction(Drive.GunAngle, Drive.Facing).ToGodot();
            var muzzle = _turret.GlobalPosition + (direction * GunLength);
            _bullets.Fire(muzzle, direction, WeaponTuning.HeavyMachineGun, GunLength);
            _flash.ShowAt(muzzle, _turret.Rotation);
            GetNode<AudioStreamPlayer2D>("%ShotSound").Play();
        }

        if (orders.FiresShell)
        {
            var muzzle = _cannon.GlobalPosition;
            Rocket.Fire(this, muzzle, new Vector2(_look.Scale.X, 0), BarrelLength, shell: true);
            _blast.ShowAt(muzzle);
        }
    }

    /// <summary>The pit reports a fall during the physics flush: eject on the next step.</summary>
    internal void Sink() => _sinking = true;

    private bool Board()
    {
        foreach (var body in _door.GetOverlappingBodies())
        {
            if (body is Player player && Drive.Enter(player.Life))
            {
                _driver = player;
                _driver.Ride(this);
                _door.Monitoring = false;
                _hull.SetCollisionLayerValue(PhysicsLayers.PlayerHurtbox, true);
                GetNode<AudioStreamPlayer2D>("%BoardSound").Play();
                return true;
            }
        }

        return false;
    }

    private void Move(TankOrders orders, float delta)
    {
        var fall = Mathf.Min(Velocity.Y + (MovementTuning.Gravity * delta), MovementTuning.MaxFallSpeed);
        Velocity = new Vector2(orders.Speed, orders.Jumps ? -TankDrive.JumpSpeed : fall);
        MoveAndSlide();
    }

    private void TakeHit()
    {
        if (_driver is null || _driver.Life.GodMode)
        {
            return;
        }

        Drive.TakeHit();
        if (Drive.Phase == TankPhase.Destroyed)
        {
            Burst(launched: false);
            return;
        }

        GetNode<AudioStreamPlayer2D>("%HitSound").Play();
        _hit?.Kill();
        _look.Modulate = new Color(8, 8, 8);
        _hit = CreateTween();
        _hit.TweenProperty(_look, "modulate", Colors.White, 0.12);
    }

    private void Eject()
    {
        if (_driver is not null)
        {
            _driver.Eject(_sinking ? _driver.LastCheckpoint : GlobalPosition);
            _driver = null;
            _hull.CollisionLayer = 0;
            GetNode<AudioStreamPlayer2D>("%EjectSound").Play();
        }
    }

    private void Burst(bool launched)
    {
        Drive.Destroy();
        Eject();
        SetPhysicsProcess(false);
        _look.Hide();
        GetNode<BrickBurst>("%Bricks").Burst();
        var events = Level.EventsOf(this);
        if (launched)
        {
            _explosion.Burst(events, hitsEnemies: true, source: Attack.Rocket);
        }
        else
        {
            _explosion.Wreck(events);
        }
    }
}
