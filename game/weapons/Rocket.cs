using System.Linq;
using BlockOps.Core.Events;
using BlockOps.Core.Vehicles;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A bazooka rocket accelerates in a straight line and explodes against a wall or the player. Shooting it down turns
/// its blast against the enemies. The player's rocket homes gently on the nearest enemy ahead.
/// </summary>
public partial class Rocket : Node2D
{
    public const string ScenePath = "res://weapons/Rocket.tscn";

    public static readonly StringName PlayerRockets = "player_rockets";

    /// <summary>How far ahead of its middle its nose is, in pixels.</summary>
    private const float Nose = 7f;

    private const uint PlayerHurtboxLayerBit = 1u << (PhysicsLayers.PlayerHurtbox - 1);

    private AnimatedSprite2D _look = null!;
    private CpuParticles2D _smoke = null!;
    private CollisionShape2D _hurtShape = null!;
    private Explosion _explosion = null!;
    private AudioStreamPlayer2D _launchSound = null!;
    private PhysicsRayQueryParameters2D _ray = null!;
    private GameEvents _events = new();
    private Vector2 _rayStart;
    private Vector2 _direction;
    private float _speed;
    private Flight _flight;

    private enum Flight
    {
        Bazooka,
        Guided,
        Shell,
    }

    /// <summary>Whether it has exploded. It frees itself once its explosion is over, seen and heard.</summary>
    public bool HasExploded { get; private set; }

    public override void _Ready()
    {
        _look = GetNode<AnimatedSprite2D>("%Look");
        _smoke = GetNode<CpuParticles2D>("%Smoke");
        _hurtShape = GetNode<CollisionShape2D>("%HurtShape");
        _explosion = GetNode<Explosion>("%Explosion");
        _launchSound = GetNode<AudioStreamPlayer2D>("%LaunchSound");
        _explosion.Finished += QueueFree;
        GetNode<Hurtbox>("%Hurtbox").HitTaken += _ => Explode(shotDown: true);
        _ray = new PhysicsRayQueryParameters2D
        {
            CollisionMask = (1u << (PhysicsLayers.World - 1)) | PlayerHurtboxLayerBit,
            CollideWithAreas = true,
            HitFromInside = true,
        };
    }

    /// <summary>
    /// Launches it from <paramref name="origin"/>, to the right if <paramref name="direction"/> is 1, to the left if it
    /// is -1. Its blast raises its events through <paramref name="events"/>. It also explodes against someone along the
    /// <paramref name="barrel"/> pixels behind its origin. Call it once it is in the scene tree.
    /// </summary>
    public void Launch(Vector2 origin, int direction, GameEvents events, float barrel = 0)
    {
        _speed = WeaponTuning.RocketLaunchSpeed;
        Start(origin, new Vector2(direction, 0), events, barrel);
    }

    /// <summary>Fires a rocket for the player. It belongs to the level and outlives the weapon.</summary>
    public static void Fire(Node shooter, Vector2 origin, Vector2 direction, float barrel, bool shell = false)
    {
        var rocket = GD.Load<PackedScene>(ScenePath).Instantiate<Rocket>();
        (Level.Of(shooter) ?? shooter.GetParent()).AddChild(rocket);
        rocket._flight = shell ? Flight.Shell : Flight.Guided;
        if (!shell)
        {
            rocket.AddToGroup(PlayerRockets);
        }

        rocket._hurtShape.Disabled = true;
        rocket._ray.CollisionMask = (1u << (PhysicsLayers.World - 1)) | (1u << (PhysicsLayers.EnemyHurtboxes - 1));
        rocket._speed = shell ? TankDrive.ShellSpeed : WeaponTuning.RocketLauncher.ShotSpeed;
        rocket._look.Play(shell ? "shell" : "guided");
        rocket._launchSound.PitchScale = shell ? 0.7f : 1.2f;
        rocket.Start(origin, direction, Level.EventsOf(shooter), barrel);
    }

    private void Start(Vector2 origin, Vector2 direction, GameEvents events, float barrel)
    {
        GlobalPosition = origin;
        _rayStart = origin - (direction * barrel);
        _direction = direction;
        _events = events;
        PointAlongFlight();
        _smoke.Emitting = true;
        _launchSound.Play();
    }

    public override void _PhysicsProcess(double delta)
    {
        var screen = this.GetScreenRect();
        if (_flight == Flight.Guided)
        {
            var targets = GetTree().GetNodesInGroup(FootSoldier.Group).OfType<FootSoldier>()
                .Where(soldier => screen.HasPoint(soldier.GlobalPosition))
                .Select(soldier => soldier.AimPoint.ToNumerics());
            var position = GlobalPosition.ToNumerics();
            var heading = _direction.ToNumerics();
            var target = RocketFlight.NearestAhead(position, heading, targets);
            _direction = RocketFlight.Steer(position, heading, target, (float)delta).ToGodot();
            PointAlongFlight();
        }
        else if (_flight == Flight.Bazooka)
        {
            _speed = Mathf.Min(_speed + (WeaponTuning.RocketAcceleration * (float)delta), WeaponTuning.RocketTopSpeed);
        }

        var step = _direction * _speed * (float)delta;
        _ray.From = _rayStart;
        _ray.To = GlobalPosition + step + (_direction * Nose);
        using var hit = GetWorld2D().DirectSpaceState.IntersectRay(_ray);
        if (hit.Count > 0)
        {
            GlobalPosition = hit["position"].AsVector2();
            Explode(shotDown: false);
            return;
        }

        GlobalPosition += step;
        _rayStart = GlobalPosition;
        if (!screen.Grow(Nose).HasPoint(GlobalPosition))
        {
            QueueFree();
        }
    }

    private void PointAlongFlight()
    {
        _look.FlipH = _direction.X < 0;
        _look.Rotation = (_look.FlipH ? -_direction : _direction).Angle();
        _smoke.Position = -_direction * Nose;
        _smoke.Direction = -_direction;
    }

    /// <summary>
    /// Explodes where it is: at the player, or, <paramref name="shotDown"/> by him, at the enemies around it.
    /// </summary>
    private void Explode(bool shotDown)
    {
        if (HasExploded)
        {
            return;
        }

        HasExploded = true;
        SetPhysicsProcess(false);
        // Its own blast must not find it.
        _hurtShape.Disabled = true;
        _look.Visible = false;
        _smoke.Emitting = false;
        if (_flight == Flight.Guided)
        {
            RemoveFromGroup(PlayerRockets);
        }

        var friendly = _flight != Flight.Bazooka;
        _explosion.Burst(_events, hitsEnemies: friendly || shotDown, source: friendly ? Attack.Rocket : Attack.Grenade);
    }
}
