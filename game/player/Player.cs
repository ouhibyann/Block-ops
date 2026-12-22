using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The player's trooper. Each physics frame it reads the controls, lets <see cref="PlayerMovement"/> decide the
/// movement, then moves the body and shows the stance. Last, it aims with <see cref="Aiming"/> and fires its pistol
/// when the <see cref="Trigger"/> allows, from the gun of the pose it now shows.
/// </summary>
public partial class Player : CharacterBody2D
{
    public const string ScenePath = "res://player/Player.tscn";

    private const uint PlatformsLayerBit = 1u << (PhysicsLayers.Platforms - 1);

    private static readonly WeaponStats Weapon = WeaponTuning.Pistol;

    private CollisionShape2D _standingShape = null!;
    private CollisionShape2D _crouchingShape = null!;
    private Node2D _look = null!;
    private Node2D _standingLook = null!;
    private Node2D _crouchingLook = null!;
    private Node2D _aimForward = null!;
    private Node2D _aimUp = null!;
    private Node2D _aimDown = null!;
    private Node2D _aimCrouching = null!;
    private BulletPool _bullets = null!;
    private float _halfWidth;
    private float _headroom;
    private TriggerState _trigger;

    /// <summary>Movement state after the last physics frame: stance, facing and timers.</summary>
    public MovementState Movement { get; private set; }

    /// <summary>Aim after the last physics frame.</summary>
    public Aim Aim { get; private set; }

    public override void _Ready()
    {
        _standingShape = GetNode<CollisionShape2D>("%StandingShape");
        _crouchingShape = GetNode<CollisionShape2D>("%CrouchingShape");
        _look = GetNode<Node2D>("%Look");
        _standingLook = GetNode<Node2D>("%StandingLook");
        _crouchingLook = GetNode<Node2D>("%CrouchingLook");
        _aimForward = GetNode<Node2D>("%AimForward");
        _aimUp = GetNode<Node2D>("%AimUp");
        _aimDown = GetNode<Node2D>("%AimDown");
        _aimCrouching = GetNode<Node2D>("%AimCrouching");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(Weapon.MaxShotsOnScreen);

        var standingSize = _standingShape.Shape.GetRect().Size;
        _halfWidth = standingSize.X / 2;
        _headroom = standingSize.Y - _crouchingShape.Shape.GetRect().Size.Y;
    }

    public override void _PhysicsProcess(double delta)
    {
        var input = new MovementInput
        {
            MoveX = Input.GetAxis(InputActions.MoveLeft, InputActions.MoveRight),
            Down = Input.IsActionPressed(InputActions.MoveDown),
            JumpPressed = Input.IsActionJustPressed(InputActions.Jump),
            JumpHeld = Input.IsActionPressed(InputActions.Jump),
        };
        var body = new BodySnapshot
        {
            Velocity = Velocity.ToNumerics(),
            OnFloor = IsOnFloor(),
            OnOneWayPlatform = IsOnOneWayPlatform(),
            // Standing up needs the room the crouching shape would sweep, rising to the standing height.
            UnderLowCeiling = Movement.IsCrouching && TestMove(GlobalTransform, new Vector2(0, -_headroom)),
        };

        var step = PlayerMovement.Step(Movement, input, body, (float)delta);
        if (step.State.IsCrouching != Movement.IsCrouching)
        {
            SetStance(step.State.IsCrouching);
        }

        Movement = step.State;
        SetCollisionMaskValue(PhysicsLayers.Platforms, !Movement.IsDroppingThrough);
        Velocity = step.Velocity.ToGodot();
        MoveAndSlide();
        KeepOnScreen();
        _look.Scale = new Vector2(Movement.Facing == Facing.Left ? -1 : 1, 1);
        AimAndShoot((float)delta);
    }

    /// <summary>Shows the aim, then fires. It runs once the body has moved and turned, so shots leave the gun.</summary>
    private void AimAndShoot(float delta)
    {
        Aim = Aiming.Resolve(
            Input.GetAxis(InputActions.MoveUp, InputActions.MoveDown), IsOnFloor(), Movement.IsCrouching);
        _aimForward.Visible = Aim == Aim.Forward;
        _aimUp.Visible = Aim == Aim.Up;
        _aimDown.Visible = Aim == Aim.Down;

        var trigger = Trigger.Step(
            _trigger, Weapon, Input.IsActionJustPressed(InputActions.Shoot), _bullets.Flying, delta);
        _trigger = trigger.State;
        if (trigger.Fires)
        {
            var pose = Movement.IsCrouching ? _aimCrouching
                : Aim == Aim.Up ? _aimUp
                : Aim == Aim.Down ? _aimDown
                : _aimForward;
            var muzzle = pose.GetNode<Marker2D>("Muzzle").GlobalPosition;
            _bullets.Fire(muzzle, Aiming.Direction(Aim, Movement.Facing).ToGodot(), Weapon);
        }
    }

    /// <summary>Whether the floor under the body is a one-way platform, from the collisions of its last move.</summary>
    private bool IsOnOneWayPlatform()
    {
        if (!IsOnFloor())
        {
            return false;
        }

        for (var i = 0; i < GetSlideCollisionCount(); i++)
        {
            using var collision = GetSlideCollision(i);
            if (collision.GetAngle(UpDirection) <= FloorMaxAngle
                && (PhysicsServer2D.BodyGetCollisionLayer(collision.GetColliderRid()) & PlatformsLayerBit) != 0)
            {
                return true;
            }
        }

        return false;
    }

    private void SetStance(bool crouching)
    {
        _standingShape.Disabled = crouching;
        _crouchingShape.Disabled = !crouching;
        _standingLook.Visible = !crouching;
        _crouchingLook.Visible = crouching;
    }

    /// <summary>Stops the body at the edges of the screen, wherever the view of the level is.</summary>
    private void KeepOnScreen()
    {
        var screen = this.GetScreenRect();
        var x = PlayerMovement.KeepOnScreen(GlobalPosition.X, _halfWidth, screen.Position.X, screen.End.X);
        GlobalPosition = GlobalPosition with { X = x };
    }
}
