using BlockOps.Core.Movement;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The player's trooper. Each physics frame it reads the controls, lets <see cref="PlayerMovement"/> decide the
/// movement, then moves the body and shows the stance.
/// </summary>
public partial class Player : CharacterBody2D
{
    public const string ScenePath = "res://player/Player.tscn";

    private const uint PlatformsLayerBit = 1u << (PhysicsLayers.Platforms - 1);

    private CollisionShape2D _standingShape = null!;
    private CollisionShape2D _crouchingShape = null!;
    private Node2D _look = null!;
    private Node2D _standingLook = null!;
    private Node2D _crouchingLook = null!;
    private float _halfWidth;
    private float _headroom;

    /// <summary>Movement state after the last physics frame: stance, facing and timers.</summary>
    public MovementState Movement { get; private set; }

    public override void _Ready()
    {
        _standingShape = GetNode<CollisionShape2D>("%StandingShape");
        _crouchingShape = GetNode<CollisionShape2D>("%CrouchingShape");
        _look = GetNode<Node2D>("%Look");
        _standingLook = GetNode<Node2D>("%StandingLook");
        _crouchingLook = GetNode<Node2D>("%CrouchingLook");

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
        var screen = GetCanvasTransform().AffineInverse() * GetViewportRect();
        var x = PlayerMovement.KeepOnScreen(GlobalPosition.X, _halfWidth, screen.Position.X, screen.End.X);
        GlobalPosition = GlobalPosition with { X = x };
    }
}
