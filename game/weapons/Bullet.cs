using BlockOps.Core.Combat;
using BlockOps.Core.Weapons;
using Godot;

namespace BlockOps.Game;

/// <summary>
/// A shot flying in a straight line. Each physics frame it casts a ray along the step it is about to make: the first
/// solid block or target hurtbox on the way stops it, and a hurtbox takes the hit. The player's shots target the
/// enemies' hurtboxes, and the enemies' shots the player's: see <see cref="TargetLayers"/>. Sparks fly back from what
/// it hits. One-way platforms let it through. It also stops once off the screen. A stopped bullet waits hidden, without
/// processing, to be fired again, while its sparks die out.
/// </summary>
/// <remarks>The scene is top level: a bullet in flight doesn't follow the node that holds it.</remarks>
public partial class Bullet : Node2D
{
    public const string ScenePath = "res://weapons/Bullet.tscn";

    private const uint WorldLayerBit = 1u << (PhysicsLayers.World - 1);

    private AnimatedSprite2D _shot = null!;
    private OneShotEffect _sparks = null!;
    private PhysicsRayQueryParameters2D _ray = null!;
    private Vector2 _rayStart;
    private Vector2 _velocity;
    private int _damage;

    /// <summary>
    /// Physics layers of the hurtboxes that the bullet hits, as a bit mask: by default, the enemies', for the player's
    /// shots. A change applies from the next shot.
    /// </summary>
    public uint TargetLayers { get; set; } = 1u << (PhysicsLayers.EnemyHurtboxes - 1);

    /// <summary>Whether the bullet is in flight: from its shot until it hits something or leaves the screen.</summary>
    public bool IsFlying { get; private set; }

    /// <summary>Whether something of the bullet shows: itself in flight, or the sparks of its last hit.</summary>
    public bool Shows => IsFlying || _sparks.Visible;

    /// <summary>Where the bullet was last fired from.</summary>
    public Vector2 Origin { get; private set; }

    /// <summary>
    /// What the shot looks like, which tells whose it is: an animation of the bullets' sprite frames, by default the
    /// player's pistol shot. Set it before the bullet is ready.
    /// </summary>
    public StringName ShotLook { get; set; } = "pistol";

    public override void _Ready()
    {
        _shot = GetNode<AnimatedSprite2D>("%Shot");
        _shot.Play(ShotLook);
        _sparks = GetNode<OneShotEffect>("%Sparks");
        _ray = new PhysicsRayQueryParameters2D
        {
            CollideWithAreas = true,
            // A gun that pokes into a wall or a target fires from inside it.
            HitFromInside = true,
        };
        Stop();
    }

    /// <summary>
    /// Fires the bullet from <paramref name="origin"/> along <paramref name="direction"/>, a unit vector. It hits what is
    /// along the <paramref name="barrel"/> pixels behind its origin too: someone too near the shooter for the muzzle.
    /// </summary>
    public void Fire(Vector2 origin, Vector2 direction, float speed, int damage, float barrel = 0)
    {
        Origin = origin;
        GlobalPosition = origin;
        _rayStart = origin - (direction * barrel);
        Rotation = direction.Angle();
        _velocity = direction * speed;
        _damage = damage;
        _ray.CollisionMask = WorldLayerBit | TargetLayers;
        IsFlying = true;
        _shot.Visible = true;
        ProcessMode = ProcessModeEnum.Inherit;
    }

    public override void _PhysicsProcess(double delta)
    {
        var target = GlobalPosition + (_velocity * (float)delta);
        _ray.From = _rayStart;
        _ray.To = target;
        using var hit = GetWorld2D().DirectSpaceState.IntersectRay(_ray);
        if (hit.Count > 0)
        {
            (hit["collider"].AsGodotObject() as Hurtbox)?.TakeHit(
                new Hit(Attack.Shot, _damage, Direction: _velocity.Normalized().ToNumerics()));
            _sparks.ShowAt(hit["position"].AsVector2(), Rotation);
            Stop();
            return;
        }

        GlobalPosition = target;
        _rayStart = target;
        if (!this.GetScreenRect().HasPoint(target))
        {
            Stop();
        }
    }

    private void Stop()
    {
        IsFlying = false;
        _shot.Visible = false;
        ProcessMode = ProcessModeEnum.Disabled;
    }
}
