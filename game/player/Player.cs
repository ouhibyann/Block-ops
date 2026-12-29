using System.Collections.Generic;
using System.Linq;
using BlockOps.Core.Animation;
using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Movement;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The player's trooper. Each physics frame it reads the controls, lets <see cref="PlayerMovement"/> decide the
/// movement, then moves the body and shows its legs, as <see cref="TrooperPose"/> rules, with the torso riding them.
/// Next, it aims with <see cref="Aiming"/> and attacks when the <see cref="Trigger"/> allows: it slashes the enemies
/// its <see cref="Knife"/> reaches, if any, or else fires the <see cref="HeldWeapon"/> in its hands. Apart from that, it
/// throws a <see cref="Grenade"/> from the hand of the stance when <see cref="GrenadeThrow"/> allows, whatever the aim.
/// Last, the torso shows the attack or the throw for a moment, or else the gun held along the aim. Each shot, slash,
/// throw, jump and landing is heard as it happens, and dust flies from its feet as it jumps and lands. The enemies'
/// attacks hit its <see cref="Hurtbox"/>, and one kills: the body falls dead with a wail, taking no orders, until
/// <see cref="PlayerLife"/> respawns it, to a rising arpeggio, with nothing but its pistol.
/// </summary>
public partial class Player : CharacterBody2D
{
    public const string ScenePath = "res://player/Player.tscn";

    /// <summary>Group of the player, where the enemies find him.</summary>
    public const string Group = "player";

    /// <summary>How far above and below the feet the ground is looked for under them, in pixels.</summary>
    private const float FootingProbeReach = 2f;

    private const uint PlatformsLayerBit = 1u << (PhysicsLayers.Platforms - 1);
    private const uint EnemyHurtboxesLayerBit = 1u << (PhysicsLayers.EnemyHurtboxes - 1);

    private static readonly StringName PistolFlash = "flash";
    private static readonly StringName HeavyFlash = "heavy";

    private readonly List<Hurtbox> _targets = [];
    private CollisionShape2D _standingShape = null!;
    private CollisionShape2D _crouchingShape = null!;
    private Hurtbox _hurtbox = null!;
    private CollisionShape2D _standingHurtShape = null!;
    private CollisionShape2D _crouchingHurtShape = null!;
    private Node2D _look = null!;
    private AnimatedSprite2D _legs = null!;
    private AnimatedSprite2D _torso = null!;
    private AnimatedSprite2D _deadLook = null!;
    private Marker2D _forwardMuzzle = null!;
    private Marker2D _upMuzzle = null!;
    private Marker2D _downMuzzle = null!;
    private Marker2D _crouchingMuzzle = null!;
    private Marker2D _heavyGun = null!;
    private Marker2D _crouchingHeavyGun = null!;
    private CpuParticles2D _casings = null!;
    private OneShotEffect _muzzleFlash = null!;
    private OneShotEffect _buckshot = null!;
    private FlameJet _flame = null!;
    private CpuParticles2D _shells = null!;
    private Marker2D _hand = null!;
    private Marker2D _crouchingHand = null!;
    private BulletPool _bullets = null!;
    private BulletPool _heavyBullets = null!;
    private Node2D _thrownGrenades = null!;
    private OneShotEffect _jumpDust = null!;
    private OneShotEffect _landDust = null!;
    private PackedScene _grenadeScene = null!;
    private AudioStreamPlayer2D _shotSound = null!;
    private AudioStreamPlayer2D _heavyShotSound = null!;
    private AudioStreamPlayer2D _shotgunSound = null!;
    private AudioStreamPlayer2D _slashSound = null!;
    private AudioStreamPlayer2D _throwSound = null!;
    private AudioStreamPlayer2D _jumpSound = null!;
    private AudioStreamPlayer2D _landSound = null!;
    private AudioStreamPlayer2D _deathSound = null!;
    private AudioStreamPlayer2D _respawnSound = null!;
    private RectangleShape2D _reachShape = null!;
    private PhysicsShapeQueryParameters2D _reachQuery = null!;
    private PhysicsShapeQueryParameters2D _blastQuery = null!;
    private PhysicsRayQueryParameters2D _footingQuery = null!;
    private float _halfWidth;
    private float _headroom;
    private TriggerState _trigger;
    private GrenadeThrowState _grenadeThrow;
    private ArmsState _arms;

    /// <summary>
    /// Where the gun points, in degrees up from forward: along the aim, or on its way there while an automatic weapon
    /// fires.
    /// </summary>
    private float _gunAngle;

    private LegsPose _legsPose;
    private Vector2 _lastFloor;
    private bool _lastFloorCrouching;

    /// <summary>
    /// Whether the body was in the air after its last move: it lands as its next move meets the floor. It starts and
    /// comes back to life on the ground.
    /// </summary>
    private bool _airborne;

    /// <summary>
    /// Events that the player and its grenades raise, such as <see cref="GameEvents.GrenadesChanged"/> and
    /// <see cref="GameEvents.LivesChanged"/>: those of its <see cref="Level"/>, from when the player is ready.
    /// </summary>
    public GameEvents Events { get; private set; } = null!;

    /// <summary>The gun in the player's hands, from when the player is ready.</summary>
    public HeldWeapon Weapon { get; private set; } = null!;

    /// <summary>The player's grenades, from when the player is ready.</summary>
    public GrenadeSupply Grenades { get; private set; } = null!;

    /// <summary>The player's lives, from when the player is ready.</summary>
    public PlayerLife Life { get; private set; } = null!;

    /// <summary>While aboard, the body follows the tank for the camera, pickups and checkpoints.</summary>
    public MiniTank? Vehicle { get; private set; }

    /// <summary>
    /// Where the feet respawn after a fall into a pit: at the last <see cref="Checkpoint"/> passed, or else where the
    /// player was when ready.
    /// </summary>
    public Vector2 LastCheckpoint { get; set; }

    /// <summary>Movement state after the last physics frame: stance, facing and timers.</summary>
    public MovementState Movement { get; private set; }

    /// <summary>Aim after the last physics frame.</summary>
    public Aim Aim { get; private set; }


    public override void _Ready()
    {
        AddToGroup(Group);
        _standingShape = GetNode<CollisionShape2D>("%StandingShape");
        _crouchingShape = GetNode<CollisionShape2D>("%CrouchingShape");
        _hurtbox = GetNode<Hurtbox>("%Hurtbox");
        _standingHurtShape = GetNode<CollisionShape2D>("%StandingHurtShape");
        _crouchingHurtShape = GetNode<CollisionShape2D>("%CrouchingHurtShape");
        _look = GetNode<Node2D>("%Look");
        _legs = GetNode<AnimatedSprite2D>("%Legs");
        _torso = GetNode<AnimatedSprite2D>("%Torso");
        _deadLook = GetNode<AnimatedSprite2D>("%DeadLook");
        _forwardMuzzle = GetNode<Marker2D>("%AimForward/Muzzle");
        _upMuzzle = GetNode<Marker2D>("%AimUp/Muzzle");
        _downMuzzle = GetNode<Marker2D>("%AimDown/Muzzle");
        _crouchingMuzzle = GetNode<Marker2D>("%AimCrouching/Muzzle");
        _heavyGun = GetNode<Marker2D>("%HeavyGun");
        _crouchingHeavyGun = GetNode<Marker2D>("%CrouchingHeavyGun");
        _casings = GetNode<CpuParticles2D>("%Casings");
        _muzzleFlash = GetNode<OneShotEffect>("%MuzzleFlash");
        _buckshot = GetNode<OneShotEffect>("%Buckshot");
        _flame = GetNode<FlameJet>("%Flame");
        _shells = GetNode<CpuParticles2D>("%Shells");
        _hand = GetNode<Marker2D>("%Hand");
        _crouchingHand = GetNode<Marker2D>("%CrouchingHand");
        _bullets = GetNode<BulletPool>("%Bullets");
        _bullets.Fill(WeaponTuning.Pistol.MaxShotsOnScreen);
        _heavyBullets = GetNode<BulletPool>("%HeavyBullets");
        _heavyBullets.Fill(WeaponTuning.HeavyMachineGun.MaxShotsOnScreen);
        _thrownGrenades = GetNode<Node2D>("%ThrownGrenades");
        _grenadeScene = GD.Load<PackedScene>(Grenade.ScenePath);
        _jumpDust = GetNode<OneShotEffect>("%JumpDust");
        _landDust = GetNode<OneShotEffect>("%LandDust");
        _shotSound = GetNode<AudioStreamPlayer2D>("%ShotSound");
        _heavyShotSound = GetNode<AudioStreamPlayer2D>("%HeavyShotSound");
        _shotgunSound = GetNode<AudioStreamPlayer2D>("%ShotgunSound");
        _slashSound = GetNode<AudioStreamPlayer2D>("%SlashSound");
        _throwSound = GetNode<AudioStreamPlayer2D>("%ThrowSound");
        _jumpSound = GetNode<AudioStreamPlayer2D>("%JumpSound");
        _landSound = GetNode<AudioStreamPlayer2D>("%LandSound");
        _deathSound = GetNode<AudioStreamPlayer2D>("%DeathSound");
        _respawnSound = GetNode<AudioStreamPlayer2D>("%RespawnSound");
        Events = Level.EventsOf(this);
        Weapon = new HeldWeapon(Events);
        Grenades = new GrenadeSupply(Events);
        Life = new PlayerLife(Events, Grenades);
        _hurtbox.HitTaken += _ => Life.TakeHit();
        LastCheckpoint = GlobalPosition;
        _lastFloor = GlobalPosition;
        _reachShape = new RectangleShape2D();
        _reachQuery = HurtboxQuery(_reachShape);
        _blastQuery = HurtboxQuery(BlastCone(WeaponTuning.Shotgun));
        _footingQuery = new PhysicsRayQueryParameters2D();
        _legs.FrameChanged += RideTorso;

        var standingSize = _standingShape.Shape.GetRect().Size;
        _halfWidth = standingSize.X / 2;
        _headroom = standingSize.Y - _crouchingShape.Shape.GetRect().Size.Y;
    }

    public override void _PhysicsProcess(double delta)
    {
        switch (Life.Step((float)delta))
        {
            case Respawn.OnTheSpot:
                RespawnAt(_lastFloor, _lastFloorCrouching);
                break;
            case Respawn.AtCheckpoint:
                RespawnAt(LastCheckpoint, crouching: false);
                break;
        }

        if (Vehicle is { } tank)
        {
            GlobalPosition = tank.GlobalPosition;
            Movement = new MovementState { Facing = tank.Drive.Facing };
            if (tank.IsOnFloor())
            {
                _lastFloor = GlobalPosition;
                _lastFloorCrouching = false;
            }

            return;
        }

        // A dead body takes no orders: it falls along its arc, then lies still.
        var input = Life.IsDead ? default : new MovementInput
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
        var velocity = step.Velocity.ToGodot();
        if (Life.IsDead && !body.OnFloor)
        {
            // Without orders to steer it, a body killed in the air flies on at the speed it had.
            velocity.X = Velocity.X;
        }

        Velocity = velocity;
        var feet = GlobalPosition;
        MoveAndSlide();
        var lands = _airborne && IsOnFloor();
        _airborne = !IsOnFloor();
        KeepOnScreen();
        _look.Scale = new Vector2(Movement.Facing == Facing.Left ? -1 : 1, 1);
        if (!Life.IsDead)
        {
            if (IsOnFloor() && HasFootingUnderFeet())
            {
                _lastFloor = GlobalPosition;
                _lastFloorCrouching = Movement.IsCrouching;
            }

            if (step.Jumps)
            {
                _jumpSound.Play();
                _jumpDust.ShowAt(feet);
            }

            if (lands)
            {
                _landSound.Play();
                _landDust.ShowAt(GlobalPosition);
            }

            ShowLegs(step.Velocity);
            var attack = AimAndAttack((float)delta);
            var throws = ThrowGrenade((float)delta);
            ShowTorso(attack, throws, (float)delta);
        }

        ShowLife();
    }

    /// <summary>
    /// A pit costs a tank or, on foot, a life even while blinking. The pit calls this during the physics flush:
    /// the tank waits until the next step to change shapes and eject the driver.
    /// </summary>
    public void FallIntoPit()
    {
        if (Vehicle is { } tank)
        {
            tank.Sink();
        }
        else
        {
            Life.Fall();
        }
    }

    internal void Ride(MiniTank tank)
    {
        Vehicle = tank;
        _hurtbox.CollisionLayer = 0;
        _casings.Emitting = false;
        _flame.Hide();
        _look.Hide();
        SetStance(crouching: false);
        Velocity = Vector2.Zero;
    }

    internal void Eject(Vector2 feet)
    {
        Vehicle = null;
        PlaceAt(feet, crouching: false);
        Velocity = Vector2.Up * MovementTuning.JumpSpeed;
        _airborne = true;
        ShowLife();
    }

    /// <summary>
    /// Moves the feet to <paramref name="feet"/>, on the ground, at once, as the debug console does to warp: the body
    /// stands there still, with no attack under way, and respawns there after a death or a fall.
    /// </summary>
    public void Teleport(Vector2 feet)
    {
        if (Vehicle is { } tank)
        {
            tank.GlobalPosition = feet;
            tank.Velocity = Vector2.Zero;
        }

        PlaceAt(feet, crouching: false);
        _lastFloor = feet;
        _lastFloorCrouching = false;
        LastCheckpoint = feet;
    }

    /// <summary>
    /// Aims and attacks, and returns the attack made, if any. It runs once the body has moved and turned, and the legs
    /// show where they carry the torso, so the knife reaches from where the body now is and shots leave the gun.
    /// </summary>
    private Attack? AimAndAttack(float delta)
    {
        Aim = Aiming.Resolve(
            Input.GetAxis(InputActions.MoveUp, InputActions.MoveDown), IsOnFloor(), Movement.IsCrouching);
        var pressed = Input.IsActionJustPressed(InputActions.Shoot);
        var held = Input.IsActionPressed(InputActions.Shoot);
        // The gun sweeps from one aim to another as it fires on, but the first shot of a press goes where he aims.
        _gunAngle = held && !pressed && !Movement.IsCrouching
            ? Aiming.Sweep(_gunAngle, Aim, Weapon.Stats.SweepTime, delta)
            : Aiming.Angle(Aim);
        FindTargetsInReach();
        var input = new TriggerInput
        {
            Pressed = pressed,
            Held = held,
            EnemyInReach = _targets.Count > 0,
            ShotsOnScreen = Weapon.Kind switch
            {
                WeaponKind.HeavyMachineGun => _heavyBullets.Flying,
                WeaponKind.RocketLauncher => GetTree().GetNodeCountInGroup(Rocket.PlayerRockets),
                WeaponKind.Shotgun or WeaponKind.Flamethrower => 0,
                _ => _bullets.Flying,
            },
        };
        var trigger = Trigger.Step(_trigger, Weapon.Stats, input, delta);
        _trigger = trigger.State;
        if (Weapon.Kind == WeaponKind.Flamethrower && held && trigger.Attack != Attack.Knife)
        {
            var pulse = trigger.Attack == Attack.Shot;
            if (pulse || _flame.Visible)
            {
                var gun = Movement.IsCrouching ? _crouchingHeavyGun : _heavyGun;
                _flame.Spray(gun.GlobalPosition, GunDirection(), pulse);
            }

            if (pulse)
            {
                Weapon.UseRound();
            }

            return trigger.Attack;
        }

        _flame.Hide();
        switch (trigger.Attack)
        {
            case Attack.Knife:
                Slash();
                break;
            case Attack.Shot:
                Shoot();
                break;
        }

        return trigger.Attack;
    }

    /// <summary>
    /// Lists the enemy hurtboxes that the knife reaches from the body, as it now stands and faces. The physics query
    /// finds the hurtboxes near the reach, as it counts touching shapes, and <see cref="Knife.Reaches"/> keeps those in
    /// it.
    /// </summary>
    private void FindTargetsInReach()
    {
        var shape = Movement.IsCrouching ? _crouchingShape : _standingShape;
        var body = (shape.GlobalTransform * shape.Shape.GetRect()).ToRectangleF();
        var zone = Knife.Zone(body, Movement.Facing).ToGodot();
        _reachShape.Size = zone.Size;
        _reachQuery.Transform = new Transform2D(0, zone.GetCenter());
        FindHurtboxes(_reachQuery);
        _targets.RemoveAll(
            hurtbox => !Knife.Reaches(body, Movement.Facing, hurtbox.GlobalBounds.ToRectangleF()));
    }

    private void FindHurtboxes(PhysicsShapeQueryParameters2D query) =>
        Hurtbox.Find(GetWorld2D().DirectSpaceState, query, _targets);

    private static PhysicsShapeQueryParameters2D HurtboxQuery(Shape2D shape) => new()
    {
        Shape = shape,
        CollisionMask = EnemyHurtboxesLayerBit,
        CollideWithAreas = true,
        CollideWithBodies = false,
    };

    /// <summary>The cone that the blast of a gun covers, from the middle of the gun, pointing right.</summary>
    private static ConvexPolygonShape2D BlastCone(WeaponStats gun)
    {
        const int sides = 4;
        var arc = Enumerable.Range(0, sides + 1).Select(
            side => Vector2.Right.Rotated(Mathf.DegToRad(gun.Spread * ((2f * side / sides) - 1))) * gun.BlastReach);
        return new ConvexPolygonShape2D { Points = [Vector2.Zero, .. arc] };
    }

    /// <summary>Hits every target in reach, with the swish of the blade.</summary>
    private void Slash()
    {
        foreach (var target in _targets)
        {
            target.TakeHit(new Hit(Attack.Knife, WeaponTuning.KnifeDamage));
        }

        _slashSound.Play();
    }

    /// <summary>
    /// Fires a round along the gun, with a crack and a flash at the muzzle. The last round of a gun leaves the pistol in
    /// his hands.
    /// </summary>
    private void Shoot()
    {
        var gun = Movement.IsCrouching ? _crouchingHeavyGun : _heavyGun;
        // The flash turns with the look, which faces the body's way: it points along the gun facing right.
        var flashAngle = Aiming.Direction(_gunAngle, Facing.Right).ToGodot().Angle();
        switch (Weapon.Kind)
        {
            case WeaponKind.HeavyMachineGun:
                var muzzle = HeavyMuzzle(gun);
                _heavyBullets.Fire(muzzle, StrayDirection(), Weapon.Stats);
                _muzzleFlash.Animation = HeavyFlash;
                _muzzleFlash.ShowAt(muzzle, flashAngle);
                _casings.Position = gun.Position;
                _heavyShotSound.Play();
                break;
            case WeaponKind.Shotgun:
                Blast(gun, flashAngle);
                break;
            case WeaponKind.RocketLauncher:
                var origin = HeavyMuzzle(gun);
                Rocket.Fire(this, origin, GunDirection(), TrooperPose.HeavyGunReach);
                _muzzleFlash.Animation = HeavyFlash;
                _muzzleFlash.ShowAt(origin, flashAngle);
                break;
            default:
                var pistol = Movement.IsCrouching ? _crouchingMuzzle
                    : Aim == Aim.Up ? _upMuzzle
                    : Aim == Aim.Down ? _downMuzzle
                    : _forwardMuzzle;
                _bullets.Fire(pistol.GlobalPosition, StrayDirection(), Weapon.Stats);
                _muzzleFlash.Animation = PistolFlash;
                _muzzleFlash.ShowAt(pistol.GlobalPosition, flashAngle);
                _shotSound.Play();
                break;
        }

        Weapon.UseRound();
    }

    /// <summary>
    /// Fires the shotgun: its blast hits everyone in its cone at once, through any cover, as the fire of it shows. The
    /// fire stays where it is as he runs on or turns, and a red shell flies out of the gun.
    /// </summary>
    private void Blast(Marker2D gun, float flashAngle)
    {
        _blastQuery.Transform = new Transform2D(GunDirection().Angle(), gun.GlobalPosition);
        FindHurtboxes(_blastQuery);
        foreach (var target in _targets)
        {
            target.TakeHit(new Hit(Attack.Shot, Weapon.Stats.Damage, Direction: GunDirection().ToNumerics()));
        }

        var side = _look.Scale.X;
        _buckshot.Scale = _look.Scale;
        _buckshot.ShowAt(HeavyMuzzle(gun), side * flashAngle);
        _shells.Position = gun.Position;
        _shells.Restart();
        _shotgunSound.Play();
        Events.RaiseShotgunFired();
    }

    /// <summary>Where a gun held at the chest ends, when it turns about <paramref name="gun"/>.</summary>
    private Vector2 HeavyMuzzle(Marker2D gun) => gun.GlobalPosition + (GunDirection() * TrooperPose.HeavyGunReach);

    private Vector2 GunDirection() => Aiming.Direction(_gunAngle, Movement.Facing).ToGodot();

    /// <summary>Where the next bullet goes: along the gun, or a little astray for one that spreads its shots.</summary>
    private Vector2 StrayDirection()
    {
        var chance = Level.Of(this)?.Random.NextDouble() ?? 0.5;
        var stray = (float)((chance * 2) - 1) * Weapon.Stats.Spread;
        return Aiming.Direction(_gunAngle + stray, Movement.Facing).ToGodot();
    }

    /// <summary>
    /// Throws a grenade forward from the hand of the stance, if <see cref="GrenadeThrow"/> allows, along the same arc
    /// whatever the aim, and returns whether it throws one.
    /// </summary>
    private bool ThrowGrenade(float delta)
    {
        var pressed = Input.IsActionJustPressed(InputActions.Grenade);
        var step = GrenadeThrow.Step(_grenadeThrow, pressed, Grenades.Count, delta);
        _grenadeThrow = step.State;
        if (!step.Throws)
        {
            return false;
        }

        Grenades.Take();
        var grenade = _grenadeScene.Instantiate<Grenade>();
        _thrownGrenades.AddChild(grenade);
        var hand = Movement.IsCrouching ? _crouchingHand : _hand;
        grenade.Throw(hand.GlobalPosition, GrenadeFlight.ThrowVelocity(Movement.Facing).ToGodot(), Events);
        _throwSound.Play();
        return true;
    }

    /// <summary>
    /// Shows the legs from the movement, whose <paramref name="velocity"/> is the one it asks for, and puts the torso
    /// where they carry it.
    /// </summary>
    private void ShowLegs(System.Numerics.Vector2 velocity)
    {
        _legsPose = TrooperPose.Legs(Movement.IsCrouching, IsOnFloor(), velocity);
        _legs.ShowAnimation(TrooperAnimations.Legs(_legsPose));
        RideTorso();
    }

    /// <summary>
    /// Puts the torso where the legs carry it at the frame they show. The legs call it as their frame changes, so the
    /// torso bobs with them between physics frames.
    /// </summary>
    private void RideTorso() => _torso.Position = new Vector2(0, TrooperPose.TorsoOffset(_legsPose, _legs.Frame));

    /// <summary>
    /// Shows over the legs what the arms do after the <paramref name="attack"/> and the throw of the frame, if any: an
    /// action shows from its start, even over the same one, for its time; the gun is held along the aim otherwise. The
    /// heavy gun spits its casings for as long as it fires.
    /// </summary>
    private void ShowTorso(Attack? attack, bool throws, float delta)
    {
        var arms = TrooperPose.Arms(_arms, Weapon.Kind, attack, throws, delta);
        _arms = arms.State;
        _torso.ShowAnimation(
            Weapon.Kind switch
            {
                WeaponKind.HeavyMachineGun =>
                    TrooperAnimations.HeavyTorso(_arms.Action, _gunAngle, Movement.IsCrouching),
                WeaponKind.Shotgun or WeaponKind.Flamethrower or WeaponKind.RocketLauncher =>
                    TrooperAnimations.LongGunTorso(Weapon.Kind, _arms.Action, Aim, Movement.IsCrouching),
                _ => TrooperAnimations.Torso(_arms.Action, Aim, Movement.IsCrouching),
            },
            arms.Starts);
        _casings.Emitting = Weapon.Kind == WeaponKind.HeavyMachineGun && _arms.Action == ArmsAction.Shoot;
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

    /// <summary>
    /// Whether the ground is right under the middle of his feet, where he can respawn on the spot. Godot keeps a body on
    /// the floor of a ledge until all but its safe margin overhangs the drop, and a body put back still there falls off.
    /// </summary>
    private bool HasFootingUnderFeet()
    {
        _footingQuery.From = GlobalPosition + (Vector2.Up * FootingProbeReach);
        _footingQuery.To = GlobalPosition + (Vector2.Down * FootingProbeReach);
        _footingQuery.CollisionMask = CollisionMask;
        return GetWorld2D().DirectSpaceState.IntersectRay(_footingQuery).Count > 0;
    }

    private void SetStance(bool crouching)
    {
        _standingShape.Disabled = crouching;
        _crouchingShape.Disabled = !crouching;
        _standingHurtShape.Disabled = crouching;
        _crouchingHurtShape.Disabled = !crouching;
    }

    /// <summary>
    /// Brings the body back to life with its feet at <paramref name="feet"/>, still, in the stance given, and with no
    /// attack under way, to the arpeggio of the respawn. The gun he died with is lost: he has his pistol.
    /// </summary>
    private void RespawnAt(Vector2 feet, bool crouching)
    {
        PlaceAt(feet, crouching);
        Weapon.Drop();
        _respawnSound.Play();
    }

    /// <summary>Puts the feet at <paramref name="feet"/>, still, in the stance given, and with no attack under way.</summary>
    private void PlaceAt(Vector2 feet, bool crouching)
    {
        GlobalPosition = feet;
        Velocity = Vector2.Zero;
        Movement = new MovementState { Facing = Movement.Facing, IsCrouching = crouching };
        SetStance(crouching);
        _trigger = default;
        _grenadeThrow = default;
        _arms = default;
        _airborne = false;
    }

    /// <summary>
    /// Shows the body alive, blinking while invulnerable, or falling dead with a wail from the moment it dies. The
    /// enemies' attacks go through it while they can't hurt it.
    /// </summary>
    private void ShowLife()
    {
        _look.Visible = !Life.IsDead && !Life.BlinksOff;
        if (Life.IsDead && !_deadLook.Visible)
        {
            _deadLook.ShowAnimation(TrooperAnimations.Die, restart: true);
            _deathSound.Play();
            _casings.Emitting = false;
            _flame.Hide();
        }

        _deadLook.Visible = Life.IsDead;
        _deadLook.Scale = _look.Scale;
        if (_hurtbox.GetCollisionLayerValue(PhysicsLayers.PlayerHurtbox) != Life.CanBeHit)
        {
            _hurtbox.SetCollisionLayerValue(PhysicsLayers.PlayerHurtbox, Life.CanBeHit);
        }
    }

    /// <summary>Stops the body at the edges of the screen, wherever the view of the level is.</summary>
    private void KeepOnScreen()
    {
        var screen = this.GetScreenRect();
        var x = PlayerMovement.KeepOnScreen(GlobalPosition.X, _halfWidth, screen.Position.X, screen.End.X);
        GlobalPosition = GlobalPosition with { X = x };
    }
}
