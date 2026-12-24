using BlockOps.Core.Combat;
using BlockOps.Core.Events;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// The rocket of a <see cref="BazookaTrooper"/>. It flies straight ahead, slowly out of the tube, then faster and faster,
/// trailing smoke. It explodes against the first solid block or the player, whom it kills within
/// <see cref="WeaponTuning.RocketKillRadius"/>. Any hit of the player's shoots it down: it then spares him, and its
/// blast hits the enemies around it.
/// </summary>
public partial class Rocket : Node2D
{
    public const string ScenePath = "res://weapons/Rocket.tscn";

    /// <summary>How far ahead of its middle its nose is, in pixels.</summary>
    private const float Nose = 7f;

    private const uint PlayerHurtboxLayerBit = 1u << (PhysicsLayers.PlayerHurtbox - 1);

    private AnimatedSprite2D _look = null!;
    private CpuParticles2D _smoke = null!;
    private CollisionShape2D _hurtShape = null!;
    private Explosion _explosion = null!;
    private AudioStreamPlayer2D _launchSound = null!;
    private PhysicsRayQueryParameters2D _ray = null!;
    private PhysicsShapeQueryParameters2D _killQuery = null!;
    private GameEvents _events = new();
    private float _rayStartX;
    private float _speed;
    private int _direction;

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
        _killQuery = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D { Radius = WeaponTuning.RocketKillRadius },
            CollisionMask = PlayerHurtboxLayerBit,
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
    }

    /// <summary>
    /// Launches it from <paramref name="origin"/>, to the right if <paramref name="direction"/> is 1, to the left if it
    /// is -1. Its blast raises its events through <paramref name="events"/>. It also explodes against someone along the
    /// <paramref name="barrel"/> pixels behind its origin. Call it once it is in the scene tree.
    /// </summary>
    public void Launch(Vector2 origin, int direction, GameEvents events, float barrel = 0)
    {
        GlobalPosition = origin;
        _rayStartX = origin.X - (direction * barrel);
        _direction = direction;
        _speed = WeaponTuning.RocketLaunchSpeed;
        _events = events;
        _look.FlipH = direction < 0;
        _smoke.Position = new Vector2(-direction * Nose, 0);
        _smoke.Direction = new Vector2(-direction, 0);
        _smoke.Emitting = true;
        _launchSound.Play();
    }

    public override void _PhysicsProcess(double delta)
    {
        _speed = Mathf.Min(_speed + (WeaponTuning.RocketAcceleration * (float)delta), WeaponTuning.RocketTopSpeed);
        var step = new Vector2(_direction * _speed * (float)delta, 0);
        _ray.From = new Vector2(_rayStartX, GlobalPosition.Y);
        _ray.To = GlobalPosition + step + new Vector2(_direction * Nose, 0);
        using var hit = GetWorld2D().DirectSpaceState.IntersectRay(_ray);
        if (hit.Count > 0)
        {
            GlobalPosition = hit["position"].AsVector2();
            Explode(shotDown: false);
            return;
        }

        GlobalPosition += step;
        _rayStartX = GlobalPosition.X;
        if (!this.GetScreenRect().Grow(Nose).HasPoint(GlobalPosition))
        {
            QueueFree();
        }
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
        _explosion.Burst(_events, hitsEnemies: shotDown);
        if (!shotDown)
        {
            HitPlayer();
        }
    }

    private void HitPlayer()
    {
        _killQuery.Transform = new Transform2D(0, GlobalPosition);
        foreach (var hit in GetWorld2D().DirectSpaceState.IntersectShape(_killQuery))
        {
            using (hit)
            {
                (hit["collider"].AsGodotObject() as Hurtbox)?.TakeHit(new Hit(Attack.Shot, 1));
            }
        }
    }
}
