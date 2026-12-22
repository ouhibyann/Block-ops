using System.Collections.Generic;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The player's trooper. Each physics frame it reads the controls, lets <see cref="PlayerMovement"/> decide the
/// movement, then moves the body and shows the stance. Last, it aims with <see cref="Aiming"/> and attacks when the
/// <see cref="Trigger"/> allows: it slashes the enemies its <see cref="Knife"/> reaches, if any, or else fires its
/// pistol from the gun of the pose it now shows. Apart from that, it throws a <see cref="Grenade"/> from the hand of the
/// pose when <see cref="GrenadeThrow"/> allows, whatever the aim.
/// </summary>
public partial class Player : CharacterBody2D
{
    public const string ScenePath = "res://player/Player.tscn";

    /// <summary>How long a slash shows instead of the gun, in seconds.</summary>
    private const float SlashShowTime = 0.15f;

    private const uint PlatformsLayerBit = 1u << (PhysicsLayers.Platforms - 1);
    private const uint EnemyHurtboxesLayerBit = 1u << (PhysicsLayers.EnemyHurtboxes - 1);

    private static readonly WeaponStats Weapon = WeaponTuning.Pistol;

    private readonly List<Hurtbox> _targets = [];
    private CollisionShape2D _standingShape = null!;
    private CollisionShape2D _crouchingShape = null!;
    private Node2D _look = null!;
    private Node2D _standingLook = null!;
    private Node2D _crouchingLook = null!;
    private Node2D _aimForward = null!;
    private Node2D _aimUp = null!;
    private Node2D _aimDown = null!;
    private Node2D _aimCrouching = null!;
    private Node2D _slash = null!;
    private Node2D _crouchingSlash = null!;
    private Marker2D _hand = null!;
    private Marker2D _crouchingHand = null!;
    private BulletPool _bullets = null!;
    private Node2D _thrownGrenades = null!;
    private PackedScene _grenadeScene = null!;
    private RectangleShape2D _reachShape = null!;
    private PhysicsShapeQueryParameters2D _reachQuery = null!;
    private float _halfWidth;
    private float _headroom;
    private TriggerState _trigger;
    private GrenadeThrowState _grenadeThrow;
    private float _slashTimeLeft;

    /// <summary>
    /// Events that the player and its grenades raise, such as <see cref="GameEvents.GrenadesChanged"/>. Set it before
    /// the player is ready.
    /// </summary>
    public GameEvents Events { get; set; } = new();

    /// <summary>The player's grenades, from when the player is ready.</summary>
    public GrenadeSupply Grenades { get; private set; } = null!;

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
        _slash = GetNode<Node2D>("%Slash");
        _crouchingSlash = GetNode<Node2D>("%CrouchingSlash");
        _hand = GetNode<Marker2D>("%Hand");
        _crouchingHand = GetNode<Marker2D>("%CrouchingHand");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(Weapon.MaxShotsOnScreen);
        _thrownGrenades = GetNode<Node2D>("%ThrownGrenades");
        _grenadeScene = GD.Load<PackedScene>(Grenade.ScenePath);
        Grenades = new GrenadeSupply(Events);
        _reachShape = new RectangleShape2D();
        _reachQuery = new PhysicsShapeQueryParameters2D
        {
            Shape = _reachShape,
            CollisionMask = EnemyHurtboxesLayerBit,
            CollideWithAreas = true,
            CollideWithBodies = false,
        };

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
        AimAndAttack((float)delta);
        ThrowGrenade((float)delta);
    }

    /// <summary>
    /// Aims, attacks, then shows the aim or the slash. It runs once the body has moved and turned, so the knife reaches
    /// from where the body now is and shots leave the gun.
    /// </summary>
    private void AimAndAttack(float delta)
    {
        Aim = Aiming.Resolve(
            Input.GetAxis(InputActions.MoveUp, InputActions.MoveDown), IsOnFloor(), Movement.IsCrouching);
        FindTargetsInReach();
        var input = new TriggerInput
        {
            Pressed = Input.IsActionJustPressed(InputActions.Shoot),
            EnemyInReach = _targets.Count > 0,
            ShotsOnScreen = _bullets.Flying,
        };
        var trigger = Trigger.Step(_trigger, Weapon, input, delta);
        _trigger = trigger.State;
        _slashTimeLeft = Mathf.Max(_slashTimeLeft - delta, 0);
        switch (trigger.Attack)
        {
            case Attack.Knife:
                Slash();
                break;
            case Attack.Shot:
                Shoot();
                break;
        }

        var slashing = _slashTimeLeft > 0;
        _slash.Visible = slashing;
        _crouchingSlash.Visible = slashing;
        _aimForward.Visible = !slashing && Aim == Aim.Forward;
        _aimUp.Visible = !slashing && Aim == Aim.Up;
        _aimDown.Visible = !slashing && Aim == Aim.Down;
        _aimCrouching.Visible = !slashing;
    }

    /// <summary>
    /// Lists the enemy hurtboxes that the knife reaches from the body, as it now stands and faces. The physics query
    /// finds the hurtboxes near the reach, as it counts touching shapes, and <see cref="Knife.Reaches"/> keeps those in
    /// it.
    /// </summary>
    private void FindTargetsInReach()
    {
        _targets.Clear();
        var shape = Movement.IsCrouching ? _crouchingShape : _standingShape;
        var body = (shape.GlobalTransform * shape.Shape.GetRect()).ToRectangleF();
        var zone = Knife.Zone(body, Movement.Facing).ToGodot();
        _reachShape.Size = zone.Size;
        _reachQuery.Transform = new Transform2D(0, zone.GetCenter());
        // The query lists each shape it meets: a hurtbox made of several shapes comes up several times.
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(_reachQuery))
        {
            using (hit)
            {
                if (hit["collider"].AsGodotObject() is Hurtbox hurtbox
                    && !_targets.Contains(hurtbox)
                    && Knife.Reaches(body, Movement.Facing, hurtbox.GlobalBounds.ToRectangleF()))
                {
                    _targets.Add(hurtbox);
                }
            }
        }
    }

    /// <summary>Hits every target in reach, and shows the slash for a moment.</summary>
    private void Slash()
    {
        foreach (var target in _targets)
        {
            target.TakeHit(new Hit(Attack.Knife, WeaponTuning.KnifeDamage));
        }

        _slashTimeLeft = SlashShowTime;
    }

    /// <summary>Fires a bullet from the gun of the stance and aim, along the aim.</summary>
    private void Shoot()
    {
        var pose = Movement.IsCrouching ? _aimCrouching
            : Aim == Aim.Up ? _aimUp
            : Aim == Aim.Down ? _aimDown
            : _aimForward;
        var muzzle = pose.GetNode<Marker2D>("Muzzle").GlobalPosition;
        _bullets.Fire(muzzle, Aiming.Direction(Aim, Movement.Facing).ToGodot(), Weapon);
    }

    /// <summary>
    /// Throws a grenade forward from the hand of the stance, if <see cref="GrenadeThrow"/> allows, along the same arc
    /// whatever the aim.
    /// </summary>
    private void ThrowGrenade(float delta)
    {
        var pressed = Input.IsActionJustPressed(InputActions.Grenade);
        var step = GrenadeThrow.Step(_grenadeThrow, pressed, Grenades.Count, delta);
        _grenadeThrow = step.State;
        if (!step.Throws)
        {
            return;
        }

        Grenades.Take();
        var grenade = _grenadeScene.Instantiate<Grenade>();
        _thrownGrenades.AddChild(grenade);
        var hand = Movement.IsCrouching ? _crouchingHand : _hand;
        grenade.Throw(hand.GlobalPosition, GrenadeFlight.ThrowVelocity(Movement.Facing).ToGodot(), Events);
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
